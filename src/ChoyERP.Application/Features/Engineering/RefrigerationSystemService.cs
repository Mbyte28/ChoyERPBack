using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Common.Extensions;
using ChoyERP.Application.Common.Interfaces;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Features.Engineering.Dtos;
using ChoyERP.Domain.Entities.Engineering;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.Application.Features.Engineering;

public sealed class RefrigerationSystemService(
    IAppDbContext db,
    IAuditService auditService,
    IDateTimeProvider clock)
{
    public async Task<PagedResult<RefrigerationSystemDto>> GetPagedAsync(
        RefrigerationSystemQuery query,
        CancellationToken cancellationToken)
    {
        var systems = SystemQueryWithDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            systems = systems.Where(s =>
                s.Code.ToLower().Contains(search)
                || s.Name.ToLower().Contains(search)
                || (s.Description != null && s.Description.ToLower().Contains(search))
                || (s.Location != null && s.Location.ToLower().Contains(search))
                || (s.RefrigerantType != null && s.RefrigerantType.ToLower().Contains(search))
                || s.Project.Code.ToLower().Contains(search)
                || s.Project.Name.ToLower().Contains(search)
                || s.Client.Name.ToLower().Contains(search)
                || (s.Installation != null
                    && (s.Installation.Code.ToLower().Contains(search)
                        || s.Installation.Name.ToLower().Contains(search))));
        }

        if (query.ProjectId is not null)
        {
            systems = systems.Where(s => s.ProjectId == query.ProjectId);
        }

        if (query.ClientId is not null)
        {
            systems = systems.Where(s => s.ClientId == query.ClientId);
        }

        if (query.InstallationId is not null)
        {
            systems = systems.Where(s => s.InstallationId == query.InstallationId);
        }

        if (query.Status is not null)
        {
            systems = systems.Where(s => s.Status == query.Status);
        }

        if (query.Type is not null)
        {
            systems = systems.Where(s => s.Type == query.Type);
        }

        if (query.ResponsibleWorkerId is not null)
        {
            systems = systems.Where(s => s.ResponsibleWorkerId == query.ResponsibleWorkerId);
        }

        systems = (query.SortBy?.ToLowerInvariant()) switch
        {
            "code" => query.SortDesc
                ? systems.OrderByDescending(s => s.Code)
                : systems.OrderBy(s => s.Code),
            "name" => query.SortDesc
                ? systems.OrderByDescending(s => s.Name).ThenBy(s => s.Code)
                : systems.OrderBy(s => s.Name).ThenBy(s => s.Code),
            "status" => query.SortDesc
                ? systems.OrderByDescending(s => s.Status).ThenBy(s => s.Code)
                : systems.OrderBy(s => s.Status).ThenBy(s => s.Code),
            "type" => query.SortDesc
                ? systems.OrderByDescending(s => s.Type).ThenBy(s => s.Code)
                : systems.OrderBy(s => s.Type).ThenBy(s => s.Code),
            "project" => query.SortDesc
                ? systems.OrderByDescending(s => s.Project.Code)
                : systems.OrderBy(s => s.Project.Code),
            "clientname" => query.SortDesc
                ? systems.OrderByDescending(s => s.Client.Name)
                : systems.OrderBy(s => s.Client.Name),
            "designDate" => query.SortDesc
                ? systems.OrderByDescending(s => s.DesignDate).ThenByDescending(s => s.Code)
                : systems.OrderBy(s => s.DesignDate).ThenBy(s => s.Code),
            _ => query.SortDesc
                ? systems.OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Code)
                : systems.OrderBy(s => s.CreatedAt).ThenBy(s => s.Code),
        };

        var page = await systems.ToPagedResultAsync(query, cancellationToken);
        return new PagedResult<RefrigerationSystemDto>(
            page.Items.Select(system => system.ToDto()).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalItems);
    }

    public async Task<RefrigerationSystemDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var system = await GetSystemOrThrowAsync(id, cancellationToken);
        return system.ToDto();
    }

    public async Task<RefrigerationSystemDto> CreateAsync(
        CreateRefrigerationSystemRequest request,
        CancellationToken cancellationToken)
    {
        var project = await EngineeringSupport.GetProjectAsync(
            db, request.ProjectId, cancellationToken);

        EngineeringSupport.EnsureProjectAcceptsDesign(project);

        var installation = await EngineeringSupport.ResolveInstallationAsync(
            db, request.InstallationId, project, cancellationToken);

        await EngineeringSupport.EnsureActiveWorkerAsync(
            db, request.ResponsibleWorkerId, cancellationToken);

        EngineeringSupport.ValidateTechnicalData(
            request.DesignTemperatureC,
            request.OperatingTemperatureMinC,
            request.OperatingTemperatureMaxC,
            request.CapacityKw);

        var system = new RefrigerationSystem
        {
            Code = await db.RefrigerationSystems
                .Select(s => s.Code)
                .NextSequentialCodeAsync("SYS-", cancellationToken),
            ProjectId = project.Id,
            ClientId = project.ClientId,
            InstallationId = installation?.Id,
            Name = request.Name.Trim(),
            Description = EngineeringSupport.TrimOrNull(request.Description),
            Type = request.Type,
            Status = RefrigerationSystemStatus.Draft,
            Location = EngineeringSupport.TrimOrNull(request.Location),
            DesignTemperatureC = request.DesignTemperatureC,
            OperatingTemperatureMinC = request.OperatingTemperatureMinC,
            OperatingTemperatureMaxC = request.OperatingTemperatureMaxC,
            CapacityKw = request.CapacityKw,
            RefrigerantType = EngineeringSupport.TrimOrNull(request.RefrigerantType),
            Specifications = EngineeringSupport.TrimOrNull(request.Specifications),
            ResponsibleWorkerId = request.ResponsibleWorkerId,
            DesignDate = request.DesignDate,
            Notes = EngineeringSupport.TrimOrNull(request.Notes),
        };

        db.RefrigerationSystems.Add(system);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.systems.created",
            nameof(RefrigerationSystem),
            system.Id.ToString(),
            details:
                $"Sistema: {system.Code} - {system.Name}. Proyecto: {project.Code}. "
                + $"Tipo: {system.Type}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(system.Id, cancellationToken);
    }

    public async Task<RefrigerationSystemDto> UpdateAsync(
        Guid id,
        UpdateRefrigerationSystemRequest request,
        CancellationToken cancellationToken)
    {
        var system = await GetSystemOrThrowAsync(id, cancellationToken);

        EngineeringSupport.EnsureSystemEditable(system);

        var installation = await EngineeringSupport.ResolveInstallationAsync(
            db, request.InstallationId, system.Project, cancellationToken);

        await EngineeringSupport.EnsureActiveWorkerAsync(
            db, request.ResponsibleWorkerId, cancellationToken);

        EngineeringSupport.ValidateTechnicalData(
            request.DesignTemperatureC,
            request.OperatingTemperatureMinC,
            request.OperatingTemperatureMaxC,
            request.CapacityKw);

        system.InstallationId = installation?.Id;
        system.Name = request.Name.Trim();
        system.Description = EngineeringSupport.TrimOrNull(request.Description);
        system.Type = request.Type;
        system.Location = EngineeringSupport.TrimOrNull(request.Location);
        system.DesignTemperatureC = request.DesignTemperatureC;
        system.OperatingTemperatureMinC = request.OperatingTemperatureMinC;
        system.OperatingTemperatureMaxC = request.OperatingTemperatureMaxC;
        system.CapacityKw = request.CapacityKw;
        system.RefrigerantType = EngineeringSupport.TrimOrNull(request.RefrigerantType);
        system.Specifications = EngineeringSupport.TrimOrNull(request.Specifications);
        system.ResponsibleWorkerId = request.ResponsibleWorkerId;
        system.DesignDate = request.DesignDate;
        system.Notes = EngineeringSupport.TrimOrNull(request.Notes);

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.systems.updated",
            nameof(RefrigerationSystem),
            system.Id.ToString(),
            details: $"Sistema actualizado: {system.Code} - {system.Name}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(system.Id, cancellationToken);
    }

    public async Task<RefrigerationSystemDto> SetStatusAsync(
        Guid id,
        SetRefrigerationSystemStatusRequest request,
        CancellationToken cancellationToken)
    {
        var system = await GetSystemOrThrowAsync(id, cancellationToken);

        if (system.Status == request.Status)
        {
            return system.ToDto();
        }

        if (!IsAllowedTransition(system.Status, request.Status))
        {
            throw new ConflictException(
                $"No se puede pasar el sistema de '{system.Status}' a '{request.Status}'.");
        }

        var today = EngineeringSupport.Today(clock);

        switch (request.Status)
        {
            case RefrigerationSystemStatus.Approved:
                if (system.Components.Count == 0)
                {
                    throw new ConflictException(
                        "El sistema debe tener al menos un componente antes de aprobarse.");
                }

                system.ApprovedDate = today;
                break;

            case RefrigerationSystemStatus.Installed:
                var installation = await EngineeringSupport.ResolveInstallationAsync(
                    db,
                    request.InstallationId ?? system.InstallationId,
                    system.Project,
                    cancellationToken);

                if (installation is null)
                {
                    throw new ConflictException(
                        "Debe indicar la instalación donde se montó el sistema.");
                }

                system.InstallationId = installation.Id;
                system.InstalledDate = today;
                break;

            case RefrigerationSystemStatus.Retired:
                system.InstalledDate ??= today;
                break;
        }

        system.Status = request.Status;

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            system.Notes = request.Notes.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.systems.status_changed",
            nameof(RefrigerationSystem),
            system.Id.ToString(),
            details: $"Sistema {system.Code} pasó a estado {system.Status}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(system.Id, cancellationToken);
    }

    public async Task<RefrigerationSystemDto> AddComponentAsync(
        Guid id,
        CreateSystemComponentRequest request,
        CancellationToken cancellationToken)
    {
        var system = await GetSystemOrThrowAsync(id, cancellationToken);

        EngineeringSupport.EnsureComponentsEditable(system);

        var item = await EngineeringSupport.ResolveInventoryItemAsync(
            db, request.InventoryItemId, cancellationToken);

        var component = new SystemComponent
        {
            SystemId = system.Id,
            InventoryItemId = item?.Id,
            Name = request.Name.Trim(),
            Type = request.Type,
            Brand = EngineeringSupport.TrimOrNull(request.Brand),
            Model = EngineeringSupport.TrimOrNull(request.Model),
            SerialNumber = EngineeringSupport.TrimOrNull(request.SerialNumber),
            Quantity = request.Quantity,
            Unit = EngineeringSupport.TrimOrNull(request.Unit),
            Capacity = EngineeringSupport.TrimOrNull(request.Capacity),
            Specifications = EngineeringSupport.TrimOrNull(request.Specifications),
            Notes = EngineeringSupport.TrimOrNull(request.Notes),
        };

        db.SystemComponents.Add(component);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.systems.component_added",
            nameof(SystemComponent),
            component.Id.ToString(),
            details: $"Componente {component.Name} agregado al sistema {system.Code}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(system.Id, cancellationToken);
    }

    public async Task<RefrigerationSystemDto> UpdateComponentAsync(
        Guid id,
        Guid componentId,
        UpdateSystemComponentRequest request,
        CancellationToken cancellationToken)
    {
        var system = await GetSystemOrThrowAsync(id, cancellationToken);

        EngineeringSupport.EnsureComponentsEditable(system);

        var component = system.Components
            .SingleOrDefault(c => c.Id == componentId)
            ?? throw new NotFoundException("Componente del sistema", componentId);

        var item = await EngineeringSupport.ResolveInventoryItemAsync(
            db, request.InventoryItemId, cancellationToken);

        component.InventoryItemId = item?.Id;
        component.Name = request.Name.Trim();
        component.Type = request.Type;
        component.Brand = EngineeringSupport.TrimOrNull(request.Brand);
        component.Model = EngineeringSupport.TrimOrNull(request.Model);
        component.SerialNumber = EngineeringSupport.TrimOrNull(request.SerialNumber);
        component.Quantity = request.Quantity;
        component.Unit = EngineeringSupport.TrimOrNull(request.Unit);
        component.Capacity = EngineeringSupport.TrimOrNull(request.Capacity);
        component.Specifications = EngineeringSupport.TrimOrNull(request.Specifications);
        component.Notes = EngineeringSupport.TrimOrNull(request.Notes);

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.systems.component_updated",
            nameof(SystemComponent),
            component.Id.ToString(),
            details: $"Componente {component.Name} actualizado en el sistema {system.Code}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(system.Id, cancellationToken);
    }

    public async Task<RefrigerationSystemDto> RemoveComponentAsync(
        Guid id,
        Guid componentId,
        CancellationToken cancellationToken)
    {
        var system = await GetSystemOrThrowAsync(id, cancellationToken);

        EngineeringSupport.EnsureComponentsEditable(system);

        var component = system.Components
            .SingleOrDefault(c => c.Id == componentId)
            ?? throw new NotFoundException("Componente del sistema", componentId);

        db.SystemComponents.Remove(component);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.systems.component_removed",
            nameof(SystemComponent),
            component.Id.ToString(),
            details: $"Componente {component.Name} eliminado del sistema {system.Code}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(system.Id, cancellationToken);
    }

    private static bool IsAllowedTransition(
        RefrigerationSystemStatus current,
        RefrigerationSystemStatus next) =>
        (current, next) switch
        {
            (RefrigerationSystemStatus.Draft, RefrigerationSystemStatus.InDesign) => true,
            (RefrigerationSystemStatus.Draft, RefrigerationSystemStatus.Approved) => true,
            (RefrigerationSystemStatus.InDesign, RefrigerationSystemStatus.Approved) => true,
            (RefrigerationSystemStatus.Approved, RefrigerationSystemStatus.Installed) => true,
            (RefrigerationSystemStatus.Installed, RefrigerationSystemStatus.Retired) => true,
            _ => false,
        };

    private IQueryable<RefrigerationSystem> SystemQueryWithDetails() =>
        db.RefrigerationSystems
            .Include(s => s.Project)
            .Include(s => s.Client)
            .Include(s => s.Installation)
            .Include(s => s.ResponsibleWorker)
            .Include(s => s.Components)
            .ThenInclude(c => c.InventoryItem)
            .Include(s => s.Documents);

    private async Task<RefrigerationSystem> GetSystemOrThrowAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await SystemQueryWithDetails()
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken)
        ?? throw new NotFoundException("Sistema de refrigeración", id);
}
