using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JaviDesk.Infrastructure.Persistence
{
    public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var connectionString = Environment.GetEnvironmentVariable("JAVIDESK_CONNECTION_STRING")
                ?? "Server=localhost;Database=JaviDesk;Trusted_Connection=True;TrustServerCertificate=True";
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(connectionString)
                .Options;
            return new ApplicationDbContext(options, new Microsoft.AspNetCore.Http.HttpContextAccessor());
        }
    }
}
