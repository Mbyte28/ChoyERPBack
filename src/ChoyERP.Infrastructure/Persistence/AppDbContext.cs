using ChoyERP.Application.Common.Interfaces;
using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Auditing;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Engineering;
using ChoyERP.Domain.Entities.Equipment;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Inventory;
using ChoyERP.Domain.Entities.Maintenance;
using ChoyERP.Domain.Entities.Sales;
using ChoyERP.Domain.Entities.Users;
using ChoyERP.Domain.Entities.Workers;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Worker> Workers => Set<Worker>();

    public DbSet<Client> Clients => Set<Client>();

    public DbSet<ClientAddress> ClientAddresses => Set<ClientAddress>();

    public DbSet<ProjectRequest> ProjectRequests => Set<ProjectRequest>();

    public DbSet<Quote> Quotes => Set<Quote>();

    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();

    public DbSet<Contract> Contracts => Set<Contract>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<RefrigerationSystem> RefrigerationSystems => Set<RefrigerationSystem>();

    public DbSet<SystemComponent> SystemComponents => Set<SystemComponent>();

    public DbSet<TechnicalDocument> TechnicalDocuments => Set<TechnicalDocument>();

    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();

    public DbSet<Sale> Sales => Set<Sale>();

    public DbSet<SaleItem> SaleItems => Set<SaleItem>();

    public DbSet<Installation> Installations => Set<Installation>();

    public DbSet<InstalledEquipment> InstalledEquipment => Set<InstalledEquipment>();

    public DbSet<EquipmentStatusChange> EquipmentStatusChanges => Set<EquipmentStatusChange>();

    public DbSet<TechnicalVisit> TechnicalVisits => Set<TechnicalVisit>();

    public DbSet<EquipmentInspection> EquipmentInspections => Set<EquipmentInspection>();

    public DbSet<InspectionMeasurement> InspectionMeasurements => Set<InspectionMeasurement>();

    public DbSet<MaintenancePlan> MaintenancePlans => Set<MaintenancePlan>();

    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    public DbSet<WorkOrderPart> WorkOrderParts => Set<WorkOrderPart>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.UpdatedAt = now;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
