using Microsoft.Extensions.DependencyInjection;
using TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;
using TechChallengeWorkshop.Application.Features.Auth.Login;
using TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicleById;
using TechChallengeWorkshop.Application.Features.Vehicles.DeleteVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicles;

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
            services.AddScoped<CreateVehicleHandler>();
            services.AddScoped<GetVehicleByIdHandler>();
            services.AddScoped<GetVehiclesHandler>();
            services.AddScoped<UpdateVehicleHandler>();
            services.AddScoped<DeleteVehicleHandler>();

            return services;
        }
    }
}
