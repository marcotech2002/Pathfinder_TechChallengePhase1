using Microsoft.Extensions.DependencyInjection;
using TechChallengeWorkshop.Application.Features.Auth.Login;

namespace TechChallengeWorkshop.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            services.AddScoped<LoginHandler>();

            return services;
        }
    }
}
