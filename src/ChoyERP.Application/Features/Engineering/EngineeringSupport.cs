using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Common.Interfaces;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Engineering;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Inventory;
using ChoyERP.Domain.Entities.Workers;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.Application.Features.Engineering;

internal static class EngineeringSupport
{
    public static DateOnly Today(IDateTimeProvider clock) =>
        DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

    public static async Task<Project> GetProjectAsync(
        IAppDbContext db,
        Guid projectId,
        CancellationToken cancellationToken) =>
        await db.Projects
            .Include(project => project.Client)
            .SingleOrDefaultAsync(project => project.Id == projectId, cancellationToken)
        ?? throw new NotFoundException("Proyecto", projectId);

    public static void EnsureProjectAcceptsDesign(Project project)
    {
        if (project.Status == ProjectStatus.Cancelled)
        {
            throw new ConflictException(
                "El proyecto está cancelado y no admite diseños de ingeniería.");
        }

        if (!project.Client.IsActive)
        {
            throw new ConflictException(
                "El cliente está inactivo y no admite diseños de ingeniería.");
        }
    }

    /// <summary>
    /// Obtiene la instalación indicada y comprueba que pertenezca al proyecto y
    /// al cliente del sistema. Devuelve <c>null</c> si no se indicó instalación.
    /// </summary>
    public static async Task<Installation?> ResolveInstallationAsync(
        IAppDbContext db,
        Guid? installationId,
        Project project,
        CancellationToken cancellationToken)
    {
        if (installationId is null)
        {
            return null;
        }

        var installation = await db.Installations
            .SingleOrDefaultAsync(i => i.Id == installationId, cancellationToken)
            ?? throw new NotFoundException("Instalación", installationId.Value);

        if (installation.Status == InstallationStatus.Cancelled)
        {
            throw new ConflictException(
                "La instalación está anulada y no admite sistemas de refrigeración.");
        }

        if (installation.ClientId != project.ClientId)
        {
            throw new ConflictException(
                "La instalación indicada no pertenece al cliente del proyecto.");
        }

        if (installation.ProjectId != project.Id)
        {
            throw new ConflictException(
                "La instalación indicada no pertenece al proyecto seleccionado.");
        }

        return installation;
    }

    /// <summary>
    /// Resuelve y valida los destinos de un documento técnico. Un documento
    /// debe apuntar al menos a un proyecto, una instalación o un sistema; los
    /// destinos indicados deben ser coherentes entre sí.
    /// </summary>
    public static async Task<DocumentTargets> ResolveDocumentTargetsAsync(
        IAppDbContext db,
        Guid? projectId,
        Guid? installationId,
        Guid? systemId,
        CancellationToken cancellationToken)
    {
        if (projectId is null && installationId is null && systemId is null)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["Target"] =
                [
                    "El documento debe asociarse al menos a un proyecto, "
                    + "una instalación o un sistema.",
                ],
            });
        }

        RefrigerationSystem? system = null;

        if (systemId is not null)
        {
            system = await db.RefrigerationSystems
                .Include(s => s.Project)
                .Include(s => s.Installation)
                .SingleOrDefaultAsync(s => s.Id == systemId.Value, cancellationToken)
                ?? throw new NotFoundException("Sistema de refrigeración", systemId.Value);

            if (projectId is not null && projectId != system.ProjectId)
            {
                throw new ConflictException(
                    "El sistema indicado no pertenece al proyecto seleccionado.");
            }

            projectId = system.ProjectId;

            if (installationId is null)
            {
                installationId = system.InstallationId;
            }
            else if (system.InstallationId is not null
                && installationId != system.InstallationId)
            {
                throw new ConflictException(
                    "El sistema indicado no pertenece a la instalación seleccionada.");
            }
        }

        Project? project = null;

        if (projectId is not null)
        {
            project = await db.Projects
                .Include(p => p.Client)
                .SingleOrDefaultAsync(p => p.Id == projectId.Value, cancellationToken)
                ?? throw new NotFoundException("Proyecto", projectId.Value);
        }

        Installation? installation = null;

        if (installationId is not null)
        {
            installation = await db.Installations
                .Include(i => i.Client)
                .SingleOrDefaultAsync(i => i.Id == installationId.Value, cancellationToken)
                ?? throw new NotFoundException("Instalación", installationId.Value);

            if (installation.Status == InstallationStatus.Cancelled)
            {
                throw new ConflictException(
                    "La instalación está anulada y no admite documentación técnica.");
            }

            if (project is not null && installation.ProjectId != project.Id)
            {
                throw new ConflictException(
                    "La instalación indicada no pertenece al proyecto seleccionado.");
            }

            if (project is null && installation.ProjectId is not null)
            {
                project = await db.Projects
                    .Include(p => p.Client)
                    .SingleOrDefaultAsync(
                        p => p.Id == installation.ProjectId, cancellationToken);
            }

            if (project is null && !installation.Client.IsActive)
            {
                throw new ConflictException(
                    "El cliente está inactivo y no admite documentación técnica nueva.");
            }
        }

        if (project is not null && !project.Client.IsActive)
        {
            throw new ConflictException(
                "El cliente está inactivo y no admite documentación técnica nueva.");
        }

        return new DocumentTargets(project, installation, system);
    }

    public static async Task EnsureActiveWorkerAsync(
        IAppDbContext db,
        Guid? workerId,
        CancellationToken cancellationToken)
    {
        if (workerId is null)
        {
            return;
        }

        var worker = await db.Workers
            .SingleOrDefaultAsync(w => w.Id == workerId.Value, cancellationToken)
            ?? throw new NotFoundException("Trabajador", workerId.Value);

        if (!worker.IsActive)
        {
            throw new ConflictException("El trabajador responsable está inactivo.");
        }
    }

    public static async Task<InventoryItem?> ResolveInventoryItemAsync(
        IAppDbContext db,
        Guid? inventoryItemId,
        CancellationToken cancellationToken)
    {
        if (inventoryItemId is null)
        {
            return null;
        }

        var item = await db.InventoryItems
            .SingleOrDefaultAsync(i => i.Id == inventoryItemId.Value, cancellationToken)
            ?? throw new NotFoundException("Artículo de almacén", inventoryItemId.Value);

        if (!item.IsActive)
        {
            throw new ConflictException(
                "El artículo de almacén está inactivo y no se puede asociar al componente.");
        }

        return item;
    }

    /// <summary>
    /// Un sistema instalado o retirado conserva su ficha como histórico y no
    /// admite modificaciones.
    /// </summary>
    public static void EnsureSystemEditable(RefrigerationSystem system)
    {
        if (system.IsFinal)
        {
            throw new ConflictException(
                "El sistema ya está instalado o fuera de servicio y no admite cambios.");
        }
    }

    /// <summary>
    /// Los componentes forman parte del diseño aprobado; solo se modifican
    /// mientras el sistema está en borrador o en elaboración.
    /// </summary>
    public static void EnsureComponentsEditable(RefrigerationSystem system)
    {
        if (system.Status is not (
            RefrigerationSystemStatus.Draft or RefrigerationSystemStatus.InDesign))
        {
            throw new ConflictException(
                "Los componentes solo se pueden modificar mientras el diseño está en "
                + "borrador o en elaboración.");
        }
    }

    public static void ValidateTechnicalData(
        decimal? designTemperatureC,
        decimal? operatingTemperatureMinC,
        decimal? operatingTemperatureMaxC,
        decimal? capacityKw)
    {
        var errors = new Dictionary<string, string[]>();

        if (operatingTemperatureMinC is not null
            && operatingTemperatureMaxC is not null
            && operatingTemperatureMinC > operatingTemperatureMaxC)
        {
            errors["OperatingTemperatureMaxC"] =
                ["La temperatura máxima no puede ser menor que la mínima."];
        }

        if (capacityKw is not null && capacityKw <= 0)
        {
            errors["CapacityKw"] = ["La capacidad debe ser mayor que cero."];
        }

        if (designTemperatureC is not null
            && operatingTemperatureMinC is not null
            && designTemperatureC < operatingTemperatureMinC)
        {
            errors["DesignTemperatureC"] =
                ["La temperatura de diseño no puede ser menor que la temperatura mínima."];
        }

        if (designTemperatureC is not null
            && operatingTemperatureMaxC is not null
            && designTemperatureC > operatingTemperatureMaxC)
        {
            errors["DesignTemperatureC"] =
                ["La temperatura de diseño no puede ser mayor que la temperatura máxima."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationAppException(errors);
        }
    }

    public static void ValidateDocumentStatus(TechnicalDocumentStatus status)
    {
        if (status is not (TechnicalDocumentStatus.Approved or TechnicalDocumentStatus.Obsolete))
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["Status"] =
                [
                    "El documento solo se puede aprobar o marcar como obsoleto.",
                ],
            });
        }
    }

    public static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

internal sealed record DocumentTargets(
    Project? Project,
    Installation? Installation,
    RefrigerationSystem? System);
