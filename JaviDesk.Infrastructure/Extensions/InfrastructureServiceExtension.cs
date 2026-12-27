using JaviDesk.Application.Auth;
using JaviDesk.Application.Devices;
using JaviDesk.Application.Sessions;
using JaviDesk.Application.Interfaces;
using JaviDesk.Infrastructure.Persistence;
using JaviDesk.Infrastructure.Repositories;
using JaviDesk.Infrastructure.Repositories.Auth;
using JaviDesk.Infrastructure.Repositories.Devices;
using JaviDesk.Infrastructure.Repositories.Sessions;
using JaviDesk.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JaviDesk.Infrastructure.Extensions
{
    public static class InfrastructureServiceExtension
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IDeviceRepository, DeviceRepository>();
            services.AddScoped<ISessionRepository, SessionRepository>();
            services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
            services.AddSingleton<IRefreshTokenProtector, RefreshTokenProtector>();
            return services;
        }
    }
}
