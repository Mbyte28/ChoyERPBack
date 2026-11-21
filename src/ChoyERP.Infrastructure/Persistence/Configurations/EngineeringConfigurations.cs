using ChoyERP.Domain.Entities.Engineering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChoyERP.Infrastructure.Persistence.Configurations;

public sealed class RefrigerationSystemConfiguration
    : IEntityTypeConfiguration<RefrigerationSystem>
{
    public void Configure(EntityTypeBuilder<RefrigerationSystem> builder)
    {
        builder.ToTable("refrigeration_systems", table =>
        {
            table.HasCheckConstraint(
                "ck_refrigeration_systems_temperatures",
                "operating_temperature_min_c IS NULL OR operating_temperature_max_c IS NULL "
                + "OR operating_temperature_min_c <= operating_temperature_max_c");
            table.HasCheckConstraint(
                "ck_refrigeration_systems_capacity",
                "capacity_kw IS NULL OR capacity_kw > 0");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Code).HasMaxLength(30).IsRequired();
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(2000);
        builder.Property(s => s.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.Location).HasMaxLength(300);
        builder.Property(s => s.DesignTemperatureC).HasPrecision(6, 2);
        builder.Property(s => s.OperatingTemperatureMinC).HasPrecision(6, 2);
        builder.Property(s => s.OperatingTemperatureMaxC).HasPrecision(6, 2);
        builder.Property(s => s.CapacityKw).HasPrecision(10, 2);
        builder.Property(s => s.RefrigerantType).HasMaxLength(100);
        builder.Property(s => s.Specifications).HasMaxLength(4000);
        builder.Property(s => s.Notes).HasMaxLength(2000);

        builder.HasIndex(s => s.Code).IsUnique();
        builder.HasIndex(s => s.ProjectId);
        builder.HasIndex(s => s.ClientId);
        builder.HasIndex(s => s.InstallationId);
        builder.HasIndex(s => s.Status);
        builder.HasIndex(s => s.Type);
        builder.HasIndex(s => s.ResponsibleWorkerId);
        builder.HasIndex(s => s.DesignDate);

        builder.Ignore(s => s.IsFinal);

        builder.HasOne(s => s.Project)
            .WithMany()
            .HasForeignKey(s => s.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Client)
            .WithMany()
            .HasForeignKey(s => s.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Installation)
            .WithMany()
            .HasForeignKey(s => s.InstallationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(s => s.ResponsibleWorker)
            .WithMany()
            .HasForeignKey(s => s.ResponsibleWorkerId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class SystemComponentConfiguration : IEntityTypeConfiguration<SystemComponent>
{
    public void Configure(EntityTypeBuilder<SystemComponent> builder)
    {
        builder.ToTable("system_components", table =>
            table.HasCheckConstraint(
                "ck_system_components_quantity", "quantity > 0"));

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(c => c.Brand).HasMaxLength(100);
        builder.Property(c => c.Model).HasMaxLength(100);
        builder.Property(c => c.SerialNumber).HasMaxLength(100);
        builder.Property(c => c.Quantity).HasPrecision(18, 3);
        builder.Property(c => c.Unit).HasMaxLength(30);
        builder.Property(c => c.Capacity).HasMaxLength(100);
        builder.Property(c => c.Specifications).HasMaxLength(2000);
        builder.Property(c => c.Notes).HasMaxLength(1000);

        builder.HasIndex(c => c.SystemId);
        builder.HasIndex(c => c.InventoryItemId);
        builder.HasIndex(c => c.Type);

        builder.HasOne(c => c.System)
            .WithMany(s => s.Components)
            .HasForeignKey(c => c.SystemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.InventoryItem)
            .WithMany()
            .HasForeignKey(c => c.InventoryItemId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class TechnicalDocumentConfiguration : IEntityTypeConfiguration<TechnicalDocument>
{
    public void Configure(EntityTypeBuilder<TechnicalDocument> builder)
    {
        builder.ToTable("technical_documents", table =>
        {
            table.HasCheckConstraint(
                "ck_technical_documents_target",
                "project_id IS NOT NULL OR installation_id IS NOT NULL OR system_id IS NOT NULL");
            table.HasCheckConstraint(
                "ck_technical_documents_file_size",
                "file_size_bytes IS NULL OR file_size_bytes >= 0");
            table.HasCheckConstraint(
                "ck_technical_documents_version", "version > 0");
            table.HasCheckConstraint(
                "ck_technical_documents_approval",
                "status <> 'Approved' OR "
                + "(approved_by_worker_id IS NOT NULL AND approved_date IS NOT NULL)");
        });

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Code).HasMaxLength(30).IsRequired();
        builder.Property(d => d.Title).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(2000);
        builder.Property(d => d.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(d => d.FileName).HasMaxLength(300).IsRequired();
        builder.Property(d => d.FileUrl).HasMaxLength(1000).IsRequired();
        builder.Property(d => d.ContentType).HasMaxLength(150);
        builder.Property(d => d.Notes).HasMaxLength(2000);

        builder.HasIndex(d => d.Code).IsUnique();
        builder.HasIndex(d => d.ProjectId);
        builder.HasIndex(d => d.InstallationId);
        builder.HasIndex(d => d.SystemId);
        builder.HasIndex(d => d.Type);
        builder.HasIndex(d => d.Status);
        builder.HasIndex(d => d.IssuedDate);
        builder.HasIndex(d => d.IssuedByWorkerId);
        builder.HasIndex(d => d.ApprovedByWorkerId);

        builder.Ignore(d => d.IsCurrent);

        builder.HasOne(d => d.Project)
            .WithMany()
            .HasForeignKey(d => d.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Installation)
            .WithMany()
            .HasForeignKey(d => d.InstallationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.System)
            .WithMany(s => s.Documents)
            .HasForeignKey(d => d.SystemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.IssuedByWorker)
            .WithMany()
            .HasForeignKey(d => d.IssuedByWorkerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(d => d.ApprovedByWorker)
            .WithMany()
            .HasForeignKey(d => d.ApprovedByWorkerId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
