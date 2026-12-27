using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JaviDesk.API.Security;
using JaviDesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace JaviDesk.Tests;

public class SessionTests
{
    [Fact]
    public async Task OnlyBoundParticipantsCanSeeAndSignal()
    {
        using var db = new SqliteConnection($"Data Source={Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False");
        db.Open();
        using var root = new WebApplicationFactory<PasswordRecovery>();
        using var app = root.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["WebRtc:StunUrls"] = "stun:stun.example.invalid:3478",
                    ["WebRtc:TurnUrls"] = "turns:turn.example.invalid:5349?transport=tcp",
                    ["WebRtc:TurnSecret"] = "test-only-shared-secret"
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(db.ConnectionString));
            });
        });
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(context.Database.IsSqlite());
        await context.Database.EnsureCreatedAsync();

        async Task<JsonElement> Post(HttpClient client, string path, object body)
        {
            var response = await client.PostAsJsonAsync("/api/" + path, body);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        }
        async Task<HttpClient> Client(string? name = null, bool login = false)
        {
            var c = app.CreateClient();
            var action = name is null ? "guest" : login ? "login" : "register";
            var data = await Post(c, "auth/" + action, new {email = name + "@example.invalid", password = "Testing-Session01", displayName = name});
            c.DefaultRequestHeaders.Authorization = new("Bearer", data.GetProperty("accessToken").GetString());
            return c;
        }
        HubConnection Hub(HttpClient c) => new HubConnectionBuilder().WithUrl("http://localhost/hubs/remote-session", options =>
        {
            options.HttpMessageHandlerFactory = _ => app.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling;
            options.AccessTokenProvider = () => Task.FromResult(c.DefaultRequestHeaders.Authorization!.Parameter);
        }).Build();

        using var owner = await Client("host");
        using var viewer = await Client("host",true);
        using var stranger = await Client("other");
        using var guest = await Client();
        using var otherGuest = await Client();
        var host = await Post(owner, "host", new {installation = new string('a',64),name="Equipo A"});
        var deviceId = host.GetProperty("device").GetProperty("id").GetGuid();
        var pairingCode = host.GetProperty("pairingCode").GetString();
        var second = await Post(owner,"host",new {installation = new string('b',64),name="Equipo B"});
        const string path = "/api/sessions";
        Assert.Equal(HttpStatusCode.BadRequest,(await guest.PostAsJsonAsync(path,new {deviceId})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await stranger.PostAsJsonAsync(path,new {deviceId,pairingCode})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await stranger.PostAsJsonAsync(path,new {deviceId})).StatusCode);
        var pending = await Post(guest,"sessions",new {pairingCode});
        var id = pending.GetProperty("id").GetGuid();
        var url = path + "/" + id;
        Assert.Equal(HttpStatusCode.BadRequest,(await guest.PostAsJsonAsync(path,new {pairingCode=second.GetProperty("pairingCode").GetString()})).StatusCode);
        foreach(var denied in new[]{stranger,otherGuest,viewer})
        {
            Assert.Equal(HttpStatusCode.NotFound,(await denied.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await denied.PostAsync(url+"/end",null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,(await denied.PostAsync(url+"/approve",null)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.NotFound,(await guest.PostAsync(url+"/approve",null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync(url+"/ice")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await owner.GetAsync(path+"/pending/"+deviceId)).StatusCode);
        await using var clientHub = Hub(guest);
        await using var agentHub = Hub(owner);
        await using var foreignHub = Hub(stranger);
        await clientHub.StartAsync();
        await agentHub.StartAsync();
        await foreignHub.StartAsync();
        await Assert.ThrowsAsync<HubException>(()=>foreignHub.InvokeAsync("JoinSession",id));
        await clientHub.InvokeAsync("JoinSession",id);
        await agentHub.InvokeAsync("JoinSession",id);
        await Assert.ThrowsAsync<HubException>(()=>agentHub.InvokeAsync("SendSignal",id,"offer","test"));
        var status = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var signal = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        clientHub.On<JsonElement>("SessionChanged", s=>{status.TrySetResult(s.GetProperty("status").GetInt32());});
        clientHub.On<string,string>("SignalReceived", (kind,data)=>{signal.TrySetResult(kind);});
        (await owner.PostAsync(url+"/approve",null)).EnsureSuccessStatusCode();
        Assert.Equal(2,await status.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(HttpStatusCode.NotFound,(await otherGuest.GetAsync(url+"/ice")).StatusCode);
        foreach (var participant in new[] { owner, guest })
        {
            var ice = await participant.GetAsync(url + "/ice");
            ice.EnsureSuccessStatusCode();
            Assert.True(ice.Headers.CacheControl?.NoStore);
            var settings = (await ice.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
            Assert.Equal(2, settings.GetArrayLength());
            Assert.EndsWith(id.ToString("N"), settings[1].GetProperty("username").GetString());
            Assert.NotEqual("test-only-shared-secret", settings[1].GetProperty("credential").GetString());
        }
        await agentHub.InvokeAsync("SendSignal",id,"offer","test");
        Assert.Equal("offer",await signal.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<HubException>(()=>clientHub.InvokeAsync("SendSignal",id,"offer","test"));
        await Assert.ThrowsAsync<HubException>(()=>clientHub.InvokeAsync("SendSignal",id,"input","test"));
        (await guest.PostAsync(url+"/end",null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound,(await guest.GetAsync(url+"/ice")).StatusCode);
        await Assert.ThrowsAsync<HubException>(()=>agentHub.InvokeAsync("SendSignal",id,"offer","test"));
        Assert.Equal(HttpStatusCode.NotFound,(await owner.PostAsync(url+"/approve",null)).StatusCode);
        var own = await Post(viewer,"sessions",new {deviceId});
        var direct = path + "/" + own.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound,(await viewer.PostAsync(direct+"/approve",null)).StatusCode);
        (await owner.PostAsync(direct+"/reject",null)).EnsureSuccessStatusCode();
        Assert.Equal(4,(await viewer.GetFromJsonAsync<JsonElement>(direct)).GetProperty("data").GetProperty("status").GetInt32());
        (await owner.PostAsJsonAsync("/api/host/"+deviceId+"/presence",false)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest,(await guest.PostAsJsonAsync(path,new {pairingCode})).StatusCode);
    }
}
