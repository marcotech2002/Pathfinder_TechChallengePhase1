using Microsoft.Extensions.DependencyInjection;
using TechChallengeWorkshop.Application.Features.Auth.Login;
using TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServices;
using TechChallengeWorkshop.Application.Features.CatalogServices.ReactivateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.RemoveCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.UpdateCatalogService;
using TechChallengeWorkshop.Application.Features.Customers.CreateCustomer;
using TechChallengeWorkshop.Application.Features.Customers.DeleteCustomer;
using TechChallengeWorkshop.Application.Features.Customers.GetCustomerById;
using TechChallengeWorkshop.Application.Features.Customers.GetCustomers;
using TechChallengeWorkshop.Application.Features.Customers.UpdateCustomer;
using TechChallengeWorkshop.Application.Features.InventoryBalances.GetInventoryBalanceByPartConsumableId;
using TechChallengeWorkshop.Application.Features.InventoryBalances.GetInventoryBalances;
using TechChallengeWorkshop.Application.Features.InventoryBalances.SetMinimumStock;
using TechChallengeWorkshop.Application.Features.InventoryMovements.GetInventoryMovements;
using TechChallengeWorkshop.Application.Features.InventoryMovements.RegisterInventoryMovement;
using TechChallengeWorkshop.Application.Features.InventoryMovements.WriteOffInventory;
using TechChallengeWorkshop.Application.Features.PartsConsumables.CreatePartConsumable;
using TechChallengeWorkshop.Application.Features.PartsConsumables.DeactivatePartConsumable;
using TechChallengeWorkshop.Application.Features.PartsConsumables.GetPartConsumableById;
using TechChallengeWorkshop.Application.Features.PartsConsumables.GetPartsConsumables;
using TechChallengeWorkshop.Application.Features.PartsConsumables.UpdatePartConsumable;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderById;
using TechChallengeWorkshop.Application.Features.ServiceOrders.GetServiceOrderDiagnosis;
using TechChallengeWorkshop.Application.Features.ServiceOrders.RecordServiceOrderDiagnosis;
using TechChallengeWorkshop.Application.Features.ServiceOrders.OpenServiceOrder;
using TechChallengeWorkshop.Application.Features.Vehicles.CreateVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.DeleteVehicle;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicleById;
using TechChallengeWorkshop.Application.Features.Vehicles.GetVehicles;
using TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle;

namespace TechChallengeWorkshop.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services)
        {
            services.AddScoped<CreateCatalogServiceHandler>();
            services.AddScoped<GetCatalogServiceByIdHandler>();
            services.AddScoped<GetCatalogServicesHandler>();
            services.AddScoped<UpdateCatalogServiceHandler>();
            services.AddScoped<RemoveCatalogServiceHandler>();
            services.AddScoped<ReactivateCatalogServiceHandler>();
            services.AddScoped<LoginHandler>();
            services.AddScoped<CreateCustomerHandler>();
            services.AddScoped<CreateCustomerValidator>();
            services.AddScoped<DeleteCustomerHandler>();
            services.AddScoped<GetCustomerByIdHandler>();
            services.AddScoped<GetCustomersHandler>();
            services.AddScoped<UpdateCustomerHandler>();
            services.AddScoped<CreateVehicleHandler>();
            services.AddScoped<GetVehicleByIdHandler>();
            services.AddScoped<GetVehiclesHandler>();
            services.AddScoped<UpdateVehicleHandler>();
            services.AddScoped<DeleteVehicleHandler>();
            services.AddScoped<CreatePartConsumableHandler>();
            services.AddScoped<GetPartConsumableByIdHandler>();
            services.AddScoped<GetPartsConsumablesHandler>();
            services.AddScoped<UpdatePartConsumableHandler>();
            services.AddScoped<DeactivatePartConsumableHandler>();
            services.AddScoped<GetInventoryBalancesHandler>();
            services.AddScoped<GetInventoryBalanceByPartConsumableIdHandler>();
            services.AddScoped<SetMinimumStockHandler>();
            services.AddScoped<RegisterInventoryMovementHandler>();
            services.AddScoped<WriteOffInventoryHandler>();
            services.AddScoped<GetInventoryMovementsHandler>();
            services.AddScoped<OpenServiceOrderHandler>();
            services.AddScoped<GetServiceOrderByIdHandler>();
            services.AddScoped<RecordServiceOrderDiagnosisHandler>();
            services.AddScoped<GetServiceOrderDiagnosisHandler>();

            return services;
        }
    }
}
