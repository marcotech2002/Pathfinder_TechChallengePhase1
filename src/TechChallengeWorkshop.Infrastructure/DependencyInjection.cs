using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure
{
    public static class DependencyInjection
    {
        /// <summary>
        /// Registration of:
        /// - Repositories
        /// - DbContext
        /// - External Integrations
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "A connection string 'DefaultConnection' não foi configurada.");

            services.AddDbContext<AppDbContext>(options =>
                options.UseMySQL(connectionString)
                    .UseSnakeCaseNamingConvention());

            return services;
        }
    }
}
