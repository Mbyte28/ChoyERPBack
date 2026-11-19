using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Common.Extensions;
using ChoyERP.Application.Common.Interfaces;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Features.Maintenance.Dtos;
using ChoyERP.Domain.Entities.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.Application.Features.Maintenance;

public sealed class TechnicalVisitService(
    IAppDbContext db,
    IAuditService auditService,
    IDateTimeProvider clock)
{
    public async Task<PagedResult<TechnicalVisitDto>> GetPagedAsync(
        TechnicalVisitQuery query,
        CancellationToken cancellationToken)
    {
        if (query.FromDate is not null
            && query.ToDate is not null
            && query.ToDate < query.FromDate)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["FromDate"] = ["La fecha inicial no puede ser posterior a la fecha final."],
            });
        }

        var visits = VisitQueryWithDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            visits = visits.Where(v =>
                v.Code.ToLower().Contains(search)
                || v.Client.Name.ToLower().Contains(search)
                || v.Installation.Code.ToLower().Contains(search)
                || v.Installation.Name.ToLower().Contains(search)
                || v.Reason.ToLower().Contains(search)
                || v.ResponsibleWorker.FirstName.ToLower().Contains(search)
                || v.ResponsibleWorker.LastName.ToLower().Contains(search));
        }

        if (query.Status is not null)
        {
            visits = visits.Where(v => v.Status == query.Status);
        }

        if (query.Purpose is not null)
        {
            visits = visits.Where(v => v.Purpose == query.Purpose);
        }

        if (query.ClientId is not null)
        {
            visits = visits.Where(v => v.ClientId == query.ClientId);
        }

        if (query.InstallationId is not null)
        {
            visits = visits.Where(v => v.InstallationId == query.InstallationId);
        }

        if (query.ResponsibleWorkerId is not null)
        {
            visits = visits.Where(v => v.ResponsibleWorkerId == query.ResponsibleWorkerId);
        }

        if (query.FromDate is not null)
        {
            visits = visits.Where(
                v => v.ScheduledDate != null && v.ScheduledDate >= query.FromDate);
        }

        if (query.ToDate is not null)
        {
            visits = visits.Where(
                v => v.ScheduledDate != null && v.ScheduledDate <= query.ToDate);
        }

        visits = (query.SortBy?.ToLowerInvariant()) switch
        {
            "code" => query.SortDesc
                ? visits.OrderByDescending(v => v.Code)
                : visits.OrderBy(v => v.Code),
            "status" => query.SortDesc
                ? visits.OrderByDescending(v => v.Status).ThenByDescending(v => v.ScheduledDate)
                : visits.OrderBy(v => v.Status).ThenBy(v => v.ScheduledDate),
            "visitdate" => query.SortDesc
                ? visits.OrderByDescending(v => v.VisitDate).ThenByDescending(v => v.Code)
                : visits.OrderBy(v => v.VisitDate).ThenBy(v => v.Code),
            "clientname" => query.SortDesc
                ? visits.OrderByDescending(v => v.Client.Name)
                : visits.OrderBy(v => v.Client.Name),
            "createdat" => query.SortDesc
                ? visits.OrderByDescending(v => v.CreatedAt)
                : visits.OrderBy(v => v.CreatedAt),
            "scheduleddate" => query.SortDesc
                ? visits.OrderByDescending(v => v.ScheduledDate).ThenByDescending(v => v.Code)
                : visits.OrderBy(v => v.ScheduledDate).ThenBy(v => v.Code),
            _ => query.SortDesc
                ? visits.OrderByDescending(v => v.ScheduledDate).ThenByDescending(v => v.Code)
                : visits.OrderBy(v => v.ScheduledDate).ThenBy(v => v.Code),
        };

        var page = await visits.ToPagedResultAsync(query, cancellationToken);
        return new PagedResult<TechnicalVisitDto>(
            page.Items.Select(visit => visit.ToDto()).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalItems);
    }

    public async Task<TechnicalVisitDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var visit = await GetVisitOrThrowAsync(id, cancellationToken);
        return visit.ToDto();
    }

    public async Task<TechnicalVisitDto> CreateAsync(
        CreateTechnicalVisitRequest request,
        CancellationToken cancellationToken)
    {
        var installation = await MaintenanceSupport.GetActiveInstallationAsync(
            db, request.InstallationId, cancellationToken);

        await MaintenanceSupport.EnsureActiveWorkerAsync(
            db, request.ResponsibleWorkerId, cancellationToken);

        var visit = new TechnicalVisit
        {
            Code = await db.TechnicalVisits
                .Select(v => v.Code)
                .NextSequentialCodeAsync("VIS-", cancellationToken),
            ClientId = installation.ClientId,
            InstallationId = installation.Id,
            Purpose = request.Purpose,
            Status = VisitStatus.Scheduled,
            ScheduledDate = request.ScheduledDate,
            ResponsibleWorkerId = request.ResponsibleWorkerId,
            Reason = request.Reason.Trim(),
            Notes = TrimOrNull(request.Notes),
        };

        db.TechnicalVisits.Add(visit);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "visits.created",
            nameof(TechnicalVisit),
            visit.Id.ToString(),
            details:
                $"Visita: {visit.Code}. Instalación: {installation.Code}. "
                + $"Motivo: {visit.Reason}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(visit.Id, cancellationToken);
    }

    public async Task<TechnicalVisitDto> UpdateAsync(
        Guid id,
        UpdateTechnicalVisitRequest request,
        CancellationToken cancellationToken)
    {
        var visit = await GetVisitOrThrowAsync(id, cancellationToken);

        if (MaintenanceSupport.IsFinal(visit.Status))
        {
            throw new ConflictException(
                "Una visita completada o anulada no se puede editar.");
        }

        await MaintenanceSupport.EnsureActiveWorkerAsync(
            db, request.ResponsibleWorkerId, cancellationToken);

        visit.Purpose = request.Purpose;
        visit.ScheduledDate = request.ScheduledDate;
        visit.ResponsibleWorkerId = request.ResponsibleWorkerId;
        visit.Reason = request.Reason.Trim();
        visit.Notes = TrimOrNull(request.Notes);

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "visits.updated",
            nameof(TechnicalVisit),
            visit.Id.ToString(),
            details: $"Visita actualizada: {visit.Code}. Motivo: {visit.Reason}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(visit.Id, cancellationToken);
    }

    public async Task<TechnicalVisitDto> RecordInspectionAsync(
        Guid id,
        RecordInspectionRequest request,
        CancellationToken cancellationToken)
    {
        var visit = await GetVisitOrThrowAsync(id, cancellationToken);

        if (visit.Status != VisitStatus.Scheduled)
        {
            throw new ConflictException(
                $"La visita está en estado '{visit.Status}' y no admite nuevas inspecciones.");
        }

        await MaintenanceSupport.EnsureEquipmentAsync(
            db, request.EquipmentId, visit.InstallationId, cancellationToken);

        var alreadyInspected = await db.EquipmentInspections.AnyAsync(
            inspection => inspection.VisitId == visit.Id
                && inspection.EquipmentId == request.EquipmentId,
            cancellationToken);

        if (alreadyInspected)
        {
            throw new ConflictException(
                "El equipo ya fue inspeccionado en esta visita. "
                + "Registre las mediciones en la inspección existente.");
        }

        var inspection = new EquipmentInspection
        {
            VisitId = visit.Id,
            EquipmentId = request.EquipmentId,
            Result = request.Result,
            Observations = TrimOrNull(request.Observations),
        };

        foreach (var measurement in request.Measurements ?? [])
        {
            inspection.Measurements.Add(new InspectionMeasurement
            {
                Name = measurement.Name.Trim(),
                Value = measurement.Value,
                Unit = TrimOrNull(measurement.Unit),
                Notes = TrimOrNull(measurement.Notes),
            });
        }

        db.EquipmentInspections.Add(inspection);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "visits.inspection_recorded",
            nameof(EquipmentInspection),
            inspection.Id.ToString(),
            details:
                $"Visita: {visit.Code}. Equipo: {request.EquipmentId}. "
                + $"Resultado: {inspection.Result}. Mediciones: {inspection.Measurements.Count}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(visit.Id, cancellationToken);
    }

    public async Task<TechnicalVisitDto> CompleteAsync(
        Guid id,
        CompleteTechnicalVisitRequest request,
        CancellationToken cancellationToken)
    {
        var visit = await GetVisitOrThrowAsync(id, cancellationToken);

        if (visit.Status != VisitStatus.Scheduled)
        {
            throw new ConflictException(
                $"La visita está en estado '{visit.Status}' y no se puede completar.");
        }

        if (string.IsNullOrWhiteSpace(request.Result))
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["Result"] = ["El resultado de la visita es obligatorio."],
            });
        }

        var today = MaintenanceSupport.Today(clock);
        var visitDate = request.VisitDate ?? today;

        if (visitDate > today)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["VisitDate"] = ["La fecha de la visita no puede ser posterior a hoy."],
            });
        }

        visit.VisitDate = visitDate;
        visit.Result = request.Result.Trim();
        visit.Status = VisitStatus.Completed;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "visits.completed",
            nameof(TechnicalVisit),
            visit.Id.ToString(),
            details:
                $"Visita completada: {visit.Code}. Fecha: {visitDate}. "
                + $"Inspecciones: {visit.Inspections.Count}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(visit.Id, cancellationToken);
    }

    public async Task<TechnicalVisitDto> CancelAsync(
        Guid id,
        CancelTechnicalVisitRequest request,
        CancellationToken cancellationToken)
    {
        var visit = await GetVisitOrThrowAsync(id, cancellationToken);

        if (MaintenanceSupport.IsFinal(visit.Status))
        {
            throw new ConflictException(
                $"La visita está en estado '{visit.Status}' y no se puede anular.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["Reason"] = ["El motivo de anulación es obligatorio."],
            });
        }

        visit.Status = VisitStatus.Cancelled;
        visit.CancellationReason = request.Reason.Trim();

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "visits.cancelled",
            nameof(TechnicalVisit),
            visit.Id.ToString(),
            details:
                $"Visita anulada: {visit.Code}. Motivo: {visit.CancellationReason}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(visit.Id, cancellationToken);
    }

    private IQueryable<TechnicalVisit> VisitQueryWithDetails() =>
        db.TechnicalVisits
            .Include(v => v.Client)
            .Include(v => v.Installation)
            .Include(v => v.ResponsibleWorker)
            .Include(v => v.Inspections)
                .ThenInclude(i => i.Equipment)
            .Include(v => v.Inspections)
                .ThenInclude(i => i.Measurements);

    private async Task<TechnicalVisit> GetVisitOrThrowAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await VisitQueryWithDetails()
            .SingleOrDefaultAsync(v => v.Id == id, cancellationToken)
        ?? throw new NotFoundException("Visita técnica", id);

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
