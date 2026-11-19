using ChoyERP.Domain.Entities.Maintenance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChoyERP.Infrastructure.Persistence.Configurations;

public sealed class TechnicalVisitConfiguration : IEntityTypeConfiguration<TechnicalVisit>
{
    public void Configure(EntityTypeBuilder<TechnicalVisit> builder)
    {
        builder.ToTable("technical_visits", table =>
        {
            table.HasCheckConstraint(
                "ck_technical_visits_completion",
                "status <> 'Completed' OR (visit_date IS NOT NULL AND result IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_technical_visits_cancellation",
                "status <> 'Cancelled' OR cancellation_reason IS NOT NULL");
        });

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Code).HasMaxLength(30).IsRequired();
        builder.Property(v => v.Purpose).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(v => v.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(v => v.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(v => v.Notes).HasMaxLength(2000);
        builder.Property(v => v.Result).HasMaxLength(5000);
        builder.Property(v => v.CancellationReason).HasMaxLength(500);

        builder.HasIndex(v => v.Code).IsUnique();
        builder.HasIndex(v => v.ClientId);
        builder.HasIndex(v => v.InstallationId);
        builder.HasIndex(v => v.ResponsibleWorkerId);
        builder.HasIndex(v => v.Status);
        builder.HasIndex(v => v.Purpose);
        builder.HasIndex(v => v.ScheduledDate);

        builder.Ignore(v => v.IsFinal);

        builder.HasOne(v => v.Client)
            .WithMany()
            .HasForeignKey(v => v.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Installation)
            .WithMany()
            .HasForeignKey(v => v.InstallationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.ResponsibleWorker)
            .WithMany()
            .HasForeignKey(v => v.ResponsibleWorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(v => v.Inspections)
            .WithOne(i => i.Visit)
            .HasForeignKey(i => i.VisitId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class EquipmentInspectionConfiguration : IEntityTypeConfiguration<EquipmentInspection>
{
    public void Configure(EntityTypeBuilder<EquipmentInspection> builder)
    {
        builder.ToTable("equipment_inspections");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Result).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(i => i.Observations).HasMaxLength(2000);

        builder.HasIndex(i => i.VisitId);
        builder.HasIndex(i => i.EquipmentId);
        builder.HasIndex(i => i.Result);
        builder.HasIndex(i => new { i.VisitId, i.EquipmentId }).IsUnique();

        builder.HasOne(i => i.Equipment)
            .WithMany()
            .HasForeignKey(i => i.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.Measurements)
            .WithOne(m => m.Inspection)
            .HasForeignKey(m => m.InspectionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class InspectionMeasurementConfiguration
    : IEntityTypeConfiguration<InspectionMeasurement>
{
    public void Configure(EntityTypeBuilder<InspectionMeasurement> builder)
    {
        builder.ToTable("inspection_measurements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Name).HasMaxLength(100).IsRequired();
        builder.Property(m => m.Value).HasPrecision(18, 4);
        builder.Property(m => m.Unit).HasMaxLength(30);
        builder.Property(m => m.Notes).HasMaxLength(500);

        builder.HasIndex(m => m.InspectionId);
    }
}

public sealed class MaintenancePlanConfiguration : IEntityTypeConfiguration<MaintenancePlan>
{
    public void Configure(EntityTypeBuilder<MaintenancePlan> builder)
    {
        builder.ToTable("maintenance_plans", table =>
        {
            table.HasCheckConstraint(
                "ck_maintenance_plans_interval",
                "frequency <> 'Custom' OR (interval_days IS NOT NULL AND interval_days > 0)");
            table.HasCheckConstraint(
                "ck_maintenance_plans_dates",
                "next_due_date >= start_date "
                + "AND (end_date IS NULL OR end_date >= start_date)");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code).HasMaxLength(30).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(2000);
        builder.Property(p => p.Frequency).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.Notes).HasMaxLength(2000);

        builder.HasIndex(p => p.Code).IsUnique();
        builder.HasIndex(p => p.ClientId);
        builder.HasIndex(p => p.InstallationId);
        builder.HasIndex(p => p.EquipmentId);
        builder.HasIndex(p => p.ResponsibleWorkerId);
        builder.HasIndex(p => p.IsActive);
        builder.HasIndex(p => p.NextDueDate);
        builder.HasIndex(p => new { p.IsActive, p.NextDueDate });

        builder.HasOne(p => p.Client)
            .WithMany()
            .HasForeignKey(p => p.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Installation)
            .WithMany()
            .HasForeignKey(p => p.InstallationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Equipment)
            .WithMany()
            .HasForeignKey(p => p.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.ResponsibleWorker)
            .WithMany()
            .HasForeignKey(p => p.ResponsibleWorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.WorkOrders)
            .WithOne(o => o.MaintenancePlan)
            .HasForeignKey(o => o.MaintenancePlanId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkOrderConfiguration : IEntityTypeConfiguration<WorkOrder>
{
    public void Configure(EntityTypeBuilder<WorkOrder> builder)
    {
        builder.ToTable("work_orders", table =>
        {
            table.HasCheckConstraint(
                "ck_work_orders_dates",
                "(scheduled_date IS NULL OR scheduled_date >= reported_date) "
                + "AND (started_date IS NULL OR started_date >= reported_date) "
                + "AND (completed_date IS NULL OR started_date IS NULL "
                + "OR completed_date >= started_date)");
            table.HasCheckConstraint(
                "ck_work_orders_completion",
                "status <> 'Completed' "
                + "OR (completed_date IS NOT NULL AND diagnosis IS NOT NULL "
                + "AND activities IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_work_orders_cancellation",
                "status <> 'Cancelled' OR cancellation_reason IS NOT NULL");
        });

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Code).HasMaxLength(30).IsRequired();
        builder.Property(o => o.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.Priority).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.Title).HasMaxLength(200).IsRequired();
        builder.Property(o => o.Description).HasMaxLength(4000);
        builder.Property(o => o.Diagnosis).HasMaxLength(4000);
        builder.Property(o => o.Solution).HasMaxLength(4000);
        builder.Property(o => o.Activities).HasMaxLength(8000);
        builder.Property(o => o.CancellationReason).HasMaxLength(500);
        builder.Property(o => o.Notes).HasMaxLength(2000);

        builder.HasIndex(o => o.Code).IsUnique();
        builder.HasIndex(o => o.ClientId);
        builder.HasIndex(o => o.InstallationId);
        builder.HasIndex(o => o.EquipmentId);
        builder.HasIndex(o => o.MaintenancePlanId);
        builder.HasIndex(o => o.AssignedWorkerId);
        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.Type);
        builder.HasIndex(o => o.Priority);
        builder.HasIndex(o => o.ReportedDate);
        builder.HasIndex(o => o.ScheduledDate);
        builder.HasIndex(o => o.CompletedDate);

        builder.Ignore(o => o.IsFinal);

        builder.HasOne(o => o.Client)
            .WithMany()
            .HasForeignKey(o => o.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.Installation)
            .WithMany()
            .HasForeignKey(o => o.InstallationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.Equipment)
            .WithMany()
            .HasForeignKey(o => o.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.AssignedWorker)
            .WithMany()
            .HasForeignKey(o => o.AssignedWorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(o => o.Parts)
            .WithOne(part => part.WorkOrder)
            .HasForeignKey(part => part.WorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class WorkOrderPartConfiguration : IEntityTypeConfiguration<WorkOrderPart>
{
    public void Configure(EntityTypeBuilder<WorkOrderPart> builder)
    {
        builder.ToTable("work_order_parts", table =>
        {
            table.HasCheckConstraint("ck_work_order_parts_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_work_order_parts_unit_cost", "unit_cost >= 0");
        });

        builder.HasKey(part => part.Id);

        builder.Property(part => part.Quantity).HasPrecision(18, 3);
        builder.Property(part => part.UnitCost).HasPrecision(18, 4);
        builder.Property(part => part.Notes).HasMaxLength(500);

        builder.HasIndex(part => part.WorkOrderId);
        builder.HasIndex(part => part.InventoryItemId);
        builder.HasIndex(part => new { part.WorkOrderId, part.InventoryItemId }).IsUnique();

        builder.Ignore(part => part.TotalCost);

        builder.HasOne(part => part.InventoryItem)
            .WithMany()
            .HasForeignKey(part => part.InventoryItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
