using System.Security.Claims;
using System.Threading.RateLimiting;
using JaviDesk.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using System.Text;
using JaviDesk.API.Filters;
using JaviDesk.Application.Auth;
using JaviDesk.Application.Devices;
using JaviDesk.Application.Sessions;
using JaviDesk.API.Hubs.Sessions;
using JaviDesk.Application.Mapping;
using JaviDesk.Application.Services;
using JaviDesk.Application.Settings;
using JaviDesk.Infrastructure.Extensions;
using JaviDesk.Infrastructure.Mail;
using JaviDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;


var builder = WebApplication.CreateBuilder(args);
var jwtSection = builder.Configuration.GetRequiredSection("JwtSettings");
builder.Services.Configure<JwtSettings>(jwtSection);
var jwtSettings = jwtSection.Get<JwtSettings>() ?? throw new InvalidOperationException("Falta JwtSettings.");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings.SecretKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
        ClockSkew = TimeSpan.Zero
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal!;
            if (principal.IsInRole("guest")) return;
            if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            {
                context.Fail("Identidad inválida.");
                return;
            }
            var services = context.HttpContext.RequestServices;
            if (!Guid.TryParse(principal.FindFirstValue("session_id"), out var sessionId) ||
                !await services.GetRequiredService<AuthService>().IsActiveAsync(id, sessionId, context.HttpContext.RequestAborted))
                context.Fail("Sesión inválida.");
        },
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(accessToken) &&
                context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});



// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddAuthorization(o => o.FallbackPolicy = o.DefaultPolicy);
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Description = "Pega solo el accessToken obtenido al iniciar sesión."
    });
    options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = []
    });
    options.OperationFilter<AnonymousOperationFilter>();
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("pairing", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 15, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("password", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
});
builder.Services.AddDataProtection();
builder.Services.AddScoped<PasswordRecovery>();
builder.Services.AddSingleton<WebRtcIceServers>();
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
builder.Services.AddSingleton<IRecoveryMailer, SmtpRecoveryMailer>();
builder.Services.AddSingleton<RecoveryMailQueue>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RecoveryMailQueue>());
builder.Services.AddAutoMapper(typeof(MappingProfile));


builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelFilter>();
});



builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});


builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<DeviceService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();


var app = builder.Build();
var localPublication = app.Configuration.GetValue<bool>("LocalPublication:Enabled");

if (localPublication)
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
if (app.Environment.IsDevelopment() || localPublication)
{
    var agentWeb = Path.Combine(AppContext.BaseDirectory, "Sharing");
    foreach (var asset in new (string Route, string File, string ContentType)[]
    {
        ("index.html", Path.Combine(agentWeb, "index.html"), "text/html; charset=utf-8"),
        ("agent.css", Path.Combine(agentWeb, "agent.css"), "text/css; charset=utf-8"),
        ("agent.js", Path.Combine(agentWeb, "agent.js"), "text/javascript; charset=utf-8"),
        ("signalr.min.js", Path.Combine(agentWeb, "signalr.min.js"), "text/javascript; charset=utf-8")
    })
    {
        app.MapGet("/compartir/" + asset.Route, (HttpContext context) =>
        {
            context.Response.Headers.ContentSecurityPolicy = localPublication
                ? "frame-ancestors 'self'" : "frame-ancestors http://localhost:4200";
            return File.Exists(asset.File)
                ? Results.File(asset.File, asset.ContentType)
                : Results.NotFound();
        }).AllowAnonymous().ExcludeFromDescription();
    }
}

app.UseMiddleware<ExceptionMiddleware>();
if (!localPublication) app.UseHttpsRedirection();

if (!localPublication) app.UseCors("AllowAll");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<RemoteSessionHub>("/hubs/remote-session", options => options.CloseOnAuthenticationExpiration = true);

app.Run();

public sealed class AnonymousOperationFilter : Swashbuckle.AspNetCore.SwaggerGen.IOperationFilter
{
    public void Apply(OpenApiOperation operation, Swashbuckle.AspNetCore.SwaggerGen.OperationFilterContext context)
    {
        if (context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            operation.Security = [];
    }
}
