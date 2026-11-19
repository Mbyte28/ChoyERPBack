using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Common.Interfaces;
using ChoyERP.Domain.Entities.Equipment;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.Application.Features.Maintenance;

internal static class MaintenanceSupport
{
    public static DateOnly Today(IDateTimeProvider clock) =>
        DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

    public static async Task<Installation> GetInstallationAsync(
        IAppDbContext db,
        Guid installationId,
        CancellationToken cancellationToken) =>
        await db.Installations
            .Include(installation => installation.Client)
            .SingleOrDefaultAsync(i => i.Id == installationId, cancellationToken)
        ?? throw new NotFoundException("Instalación", installationId);

    /// <summary>
    /// Obtiene una instalación cuyo cliente esté activo. Se usa al crear visitas,
    /// planes y órdenes, no para consultar registros históricos.
    /// </summary>
    public static async Task<Installation> GetActiveInstallationAsync(
        IAppDbContext db,
        Guid installationId,
        CancellationToken cancellationToken)
    {
        var installation = await GetInstallationAsync(db, installationId, cancellationToken);

        if (!installation.Client.IsActive)
        {
            throw new ConflictException(
                "El cliente está inactivo y no admite nuevas visitas ni mantenimientos.");
        }

        return installation;
    }

    public static async Task EnsureActiveWorkerAsync(
        IAppDbContext db,
        Guid workerId,
        CancellationToken cancellationToken)
    {
        var worker = await db.Workers
            .SingleOrDefaultAsync(w => w.Id == workerId, cancellationToken)
            ?? throw new NotFoundException("Trabajador", workerId);

        if (!worker.IsActive)
        {
            throw new ConflictException("El trabajador responsable está inactivo.");
        }
    }

    /// <summary>
    /// Valida que el equipo exista, pertenezca a la instalación indicada y no
    /// esté dado de baja. Devuelve el equipo con su artículo cargado.
    /// </summary>
    public static async Task<InstalledEquipment> EnsureEquipmentAsync(
        IAppDbContext db,
        Guid equipmentId,
        Guid installationId,
        CancellationToken cancellationToken)
    {
        var equipment = await db.InstalledEquipment
            .Include(e => e.Installation)
            .SingleOrDefaultAsync(e => e.Id == equipmentId, cancellationToken)
            ?? throw new NotFoundException("Equipo instalado", equipmentId);

        if (equipment.InstallationId != installationId)
        {
            throw new ConflictException(
                "El equipo seleccionado no pertenece a la instalación indicada.");
        }

        if (equipment.Status == EquipmentStatus.Retired)
        {
            throw new ConflictException(
                "El equipo está dado de baja y no admite visitas ni mantenimientos.");
        }

        return equipment;
    }

    public static DateOnly AddInterval(
        DateOnly date,
        MaintenanceFrequency frequency,
        int? intervalDays) =>
        frequency switch
        {
            MaintenanceFrequency.Monthly => date.AddMonths(1),
            MaintenanceFrequency.Quarterly => date.AddMonths(3),
            MaintenanceFrequency.Semiannual => date.AddMonths(6),
            MaintenanceFrequency.Annual => date.AddMonths(12),
            MaintenanceFrequency.Custom => date.AddDays(intervalDays ?? 30),
            _ => date.AddMonths(1),
        };

    /// <summary>
    /// Calcula la próxima fecha de un plan a partir de su vencimiento actual,
    /// saltando los ciclos ya cubiertos por el trabajo completado.
    /// </summary>
    public static DateOnly NextDueDate(
        DateOnly from,
        MaintenanceFrequency frequency,
        int? intervalDays,
        DateOnly completedDate)
    {
        var next = AddInterval(from, frequency, intervalDays);

        while (next <= completedDate)
        {
            next = AddInterval(next, frequency, intervalDays);
        }

        return next;
    }

    public static bool IsFinal(VisitStatus status) =>
        status is VisitStatus.Completed or VisitStatus.Cancelled;

    public static bool IsFinal(WorkOrderStatus status) =>
        status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled;
}
