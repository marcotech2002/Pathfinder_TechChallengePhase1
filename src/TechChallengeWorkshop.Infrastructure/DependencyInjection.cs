using Microsoft.Extensions.DependencyInjection;

namespace TechChallengeWorkshop.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services)
        {
            // Registro dos repositórios
            // Registro do DbContext
            // Registro das integrações externas

            return services;
        }
    }
}
