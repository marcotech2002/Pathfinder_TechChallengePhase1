using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
namespace TechChallengeWorkshop.Infrastructure.Persistence.Context
{
    public class AppDbContext : DbContext
    {
        /// <summary>
        /// Constructor
        /// 
        /// Configuration data such as connection string and others
        /// </summary>
        /// <param name="options"></param>
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Tables mapping
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<CatalogService> CatalogServices => Set<CatalogService>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();
        public DbSet<PartConsumable> PartsConsumables => Set<PartConsumable>();
        public DbSet<InventoryBalance> InventoryBalances => Set<InventoryBalance>();
        public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
        public DbSet<ServiceOrder> ServiceOrders => Set<ServiceOrder>();

        /// <summary>
        /// Fluent API for manual table configuration
        /// </summary>
        /// <param name="modelBuilder"></param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(AppDbContext).Assembly);
        }
    }
}
