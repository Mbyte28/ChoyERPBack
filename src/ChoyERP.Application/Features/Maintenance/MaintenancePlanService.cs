using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Common.Extensions;
using ChoyERP.Application.Common.Interfaces;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Features.Maintenance.Dtos;
using ChoyERP.Domain.Entities.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.Application.Features.Maintenance;

public sealed class MaintenancePlanService(
    IAppDbContext db,
    IAuditService auditService,
    IDateTimeProvider clock)
{
    public async Task<PagedResult<MaintenancePlanDto>> GetPagedAsync(
        MaintenancePlanQuery query,
        CancellationToken cancellationToken)
    {
        if (query.DueFrom is not null
            && query.DueTo is not null
            && query.DueTo < query.DueFrom)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["DueFrom"] = ["La fecha inicial no puede ser posterior a la fecha final."],
            });
        }

        var today = MaintenanceSupport.Today(clock);
        var plans = PlanQueryWithDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            plans = plans.Where(p =>
                p.Code.ToLower().Contains(search)
                || p.Name.ToLower().Contains(search)
                || (p.Description != null && p.Description.ToLower().Contains(search))
                || p.Client.Name.ToLower().Contains(search)
                || p.Installation.Code.ToLower().Contains(search)
                || p.Installation.Name.ToLower().Contains(search)
                || (p.Equipment != null
                    && (p.Equipment.Code.ToLower().Contains(search)
                        || p.Equipment.Name.ToLower().Contains(search))));
        }

        if (query.IsActive is not null)
        {
            plans = plans.Where(p => p.IsActive == query.IsActive);
        }

        if (query.Frequency is not null)
        {
            plans = plans.Where(p => p.Frequency == query.Frequency);
        }

        if (query.ClientId is not null)
        {
            plans = plans.Where(p => p.ClientId == query.ClientId);
        }

        if (query.InstallationId is not null)
        {
            plans = plans.Where(p => p.InstallationId == query.InstallationId);
        }

        if (query.EquipmentId is not null)
        {
            plans = plans.Where(p => p.EquipmentId == query.EquipmentId);
        }

        if (query.Overdue is true)
        {
            plans = plans.Where(p => p.IsActive && p.NextDueDate < today);
        }

        if (query.Overdue is false)
        {
            plans = plans.Where(p => !p.IsActive || p.NextDueDate >= today);
        }

        if (query.DueFrom is not null)
        {
            plans = plans.Where(p => p.NextDueDate >= query.DueFrom);
        }

        if (query.DueTo is not null)
        {
            plans = plans.Where(p => p.NextDueDate <= query.DueTo);
        }

        plans = (query.SortBy?.ToLowerInvariant()) switch
        {
            "code" => query.SortDesc
                ? plans.OrderByDescending(p => p.Code)
                : plans.OrderBy(p => p.Code),
            "name" => query.SortDesc
                ? plans.OrderByDescending(p => p.Name).ThenBy(p => p.Code)
                : plans.OrderBy(p => p.Name).ThenBy(p => p.Code),
            "frequency" => query.SortDesc
                ? plans.OrderByDescending(p => p.Frequency).ThenBy(p => p.NextDueDate)
                : plans.OrderBy(p => p.Frequency).ThenBy(p => p.NextDueDate),
            "clientname" => query.SortDesc
                ? plans.OrderByDescending(p => p.Client.Name)
                : plans.OrderBy(p => p.Client.Name),
            "createdat" => query.SortDesc
                ? plans.OrderByDescending(p => p.CreatedAt)
                : plans.OrderBy(p => p.CreatedAt),
            "nextduedate" => query.SortDesc
                ? plans.OrderByDescending(p => p.NextDueDate).ThenByDescending(p => p.Code)
                : plans.OrderBy(p => p.NextDueDate).ThenBy(p => p.Code),
            _ => query.SortDesc
                ? plans.OrderByDescending(p => p.NextDueDate).ThenByDescending(p => p.Code)
                : plans.OrderBy(p => p.NextDueDate).ThenBy(p => p.Code),
        };

        var page = await plans.ToPagedResultAsync(query, cancellationToken);
        return new PagedResult<MaintenancePlanDto>(
            page.Items.Select(plan => plan.ToDto(today)).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalItems);
    }

    public async Task<MaintenancePlanDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var plan = await GetPlanOrThrowAsync(id, cancellationToken);
        return plan.ToDto(MaintenanceSupport.Today(clock));
    }

    public async Task<MaintenancePlanDto> CreateAsync(
        CreateMaintenancePlanRequest request,
        CancellationToken cancellationToken)
    {
        var installation = await MaintenanceSupport.GetActiveInstallationAsync(
            db, request.InstallationId, cancellationToken);

        if (request.EquipmentId is not null)
        {
            await MaintenanceSupport.EnsureEquipmentAsync(
                db, request.EquipmentId.Value, installation.Id, cancellationToken);
        }

        await MaintenanceSupport.EnsureActiveWorkerAsync(
            db, request.ResponsibleWorkerId, cancellationToken);

        EnsureValidInterval(request.Frequency, request.IntervalDays);

        var nextDueDate = request.NextDueDate ?? request.StartDate;

        ValidateDates(request.StartDate, nextDueDate, request.EndDate);

        var plan = new MaintenancePlan
        {
            Code = await db.MaintenancePlans
                .Select(p => p.Code)
                .NextSequentialCodeAsync("MNT-", cancellationToken),
            ClientId = installation.ClientId,
            InstallationId = installation.Id,
            EquipmentId = request.EquipmentId,
            Name = request.Name.Trim(),
            Description = TrimOrNull(request.Description),
            Frequency = request.Frequency,
            IntervalDays = request.Frequency == MaintenanceFrequency.Custom
                ? request.IntervalDays
                : null,
            StartDate = request.StartDate,
            NextDueDate = nextDueDate,
            EndDate = request.EndDate,
            IsActive = true,
            ResponsibleWorkerId = request.ResponsibleWorkerId,
            Notes = TrimOrNull(request.Notes),
        };

        db.MaintenancePlans.Add(plan);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "maintenance.plans.created",
            nameof(MaintenancePlan),
            plan.Id.ToString(),
            details:
                $"Plan: {plan.Code} - {plan.Name}. Instalación: {installation.Code}. "
                + $"Frecuencia: {plan.Frequency}. Próxima fecha: {plan.NextDueDate}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(plan.Id, cancellationToken);
    }

    public async Task<MaintenancePlanDto> UpdateAsync(
        Guid id,
        UpdateMaintenancePlanRequest request,
        CancellationToken cancellationToken)
    {
        var plan = await GetPlanOrThrowAsync(id, cancellationToken);

        if (request.EquipmentId is not null)
        {
            await MaintenanceSupport.EnsureEquipmentAsync(
                db, request.EquipmentId.Value, plan.InstallationId, cancellationToken);
        }

        await MaintenanceSupport.EnsureActiveWorkerAsync(
            db, request.ResponsibleWorkerId, cancellationToken);

        EnsureValidInterval(request.Frequency, request.IntervalDays);

        var nextDueDate = request.NextDueDate ?? plan.NextDueDate;

        ValidateDates(request.StartDate, nextDueDate, request.EndDate);

        plan.EquipmentId = request.EquipmentId;
        plan.Name = request.Name.Trim();
        plan.Description = TrimOrNull(request.Description);
        plan.Frequency = request.Frequency;
        plan.IntervalDays = request.Frequency == MaintenanceFrequency.Custom
            ? request.IntervalDays
            : null;
        plan.StartDate = request.StartDate;
        plan.NextDueDate = nextDueDate;
        plan.EndDate = request.EndDate;
        plan.ResponsibleWorkerId = request.ResponsibleWorkerId;
        plan.Notes = TrimOrNull(request.Notes);

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "maintenance.plans.updated",
            nameof(MaintenancePlan),
            plan.Id.ToString(),
            details:
                $"Plan actualizado: {plan.Code} - {plan.Name}. "
                + $"Próxima fecha: {plan.NextDueDate}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(plan.Id, cancellationToken);
    }

    public async Task<MaintenancePlanDto> SetStatusAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var plan = await GetPlanOrThrowAsync(id, cancellationToken);

        if (plan.IsActive == isActive)
        {
            return plan.ToDto(MaintenanceSupport.Today(clock));
        }

        if (isActive
            && plan.EndDate is not null
            && plan.EndDate < MaintenanceSupport.Today(clock))
        {
            throw new ConflictException(
                "El plan está vencido por su fecha de fin y no se puede reactivar. "
                + "Actualice la vigencia antes de activarlo.");
        }

        plan.IsActive = isActive;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            isActive ? "maintenance.plans.activated" : "maintenance.plans.deactivated",
            nameof(MaintenancePlan),
            plan.Id.ToString(),
            details: $"Plan {(isActive ? "activado" : "desactivado")}: {plan.Code} - {plan.Name}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(plan.Id, cancellationToken);
    }

    private static void EnsureValidInterval(
        MaintenanceFrequency frequency,
        int? intervalDays)
    {
        if (frequency == MaintenanceFrequency.Custom
            && (intervalDays is null || intervalDays <= 0))
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["IntervalDays"] =
                [
                    "El intervalo en días es obligatorio y debe ser mayor que cero "
                    + "cuando la frecuencia es personalizada.",
                ],
            });
        }
    }

    private static void ValidateDates(
        DateOnly startDate,
        DateOnly nextDueDate,
        DateOnly? endDate)
    {
        var errors = new Dictionary<string, string[]>();

        if (nextDueDate < startDate)
        {
            errors["NextDueDate"] =
                ["La próxima fecha no puede ser anterior a la fecha de inicio del plan."];
        }

        if (endDate is not null && endDate < startDate)
        {
            errors["EndDate"] =
                ["El fin de vigencia no puede ser anterior a la fecha de inicio del plan."];
        }

        if (endDate is not null && nextDueDate > endDate)
        {
            errors["EndDate"] =
                ["El fin de vigencia no puede ser anterior a la próxima fecha del plan."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationAppException(errors);
        }
    }

    private IQueryable<MaintenancePlan> PlanQueryWithDetails() =>
        db.MaintenancePlans
            .Include(p => p.Client)
            .Include(p => p.Installation)
            .Include(p => p.Equipment)
            .Include(p => p.ResponsibleWorker);

    private async Task<MaintenancePlan> GetPlanOrThrowAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await PlanQueryWithDetails()
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
        ?? throw new NotFoundException("Plan de mantenimiento", id);

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
