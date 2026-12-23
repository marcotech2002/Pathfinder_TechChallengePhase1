using Microsoft.Extensions.DependencyInjection;
using TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;
using TechChallengeWorkshop.Application.Features.Auth.Login;

namespace TechChallengeWorkshop.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            services.AddScoped<CreateCatalogServiceHandler>();
            services.AddScoped<GetCatalogServiceByIdHandler>();
            services.AddScoped<LoginHandler>();

            return services;
        }
    }
}
