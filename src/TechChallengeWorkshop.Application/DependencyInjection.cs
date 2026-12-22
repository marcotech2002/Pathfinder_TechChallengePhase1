using Microsoft.Extensions.DependencyInjection;

namespace TechChallengeWorkshop.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            // Registro dos serviços da Application
            // Exemplo: services.AddScoped<IMeuServico, MeuServico>();

            services.AddScoped<Features.Vehicles.CreateVehicle.CreateVehicleHandler>();

            return services;
        }
    }
}
