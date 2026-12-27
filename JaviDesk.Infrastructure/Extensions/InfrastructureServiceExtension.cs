using JaviDesk.Application.Interfaces;
using JaviDesk.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace JaviDesk.Infrastructure.Extensions
{
    public static class InfrastructureServiceExtension
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services)
        {
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            return services;
        }
    }
}
