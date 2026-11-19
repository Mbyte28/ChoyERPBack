using ChoyERP.Application.Common.Models;
using ChoyERP.Domain.Entities.Maintenance;

namespace ChoyERP.Application.Features.Maintenance.Dtos;

public sealed record TechnicalVisitDto(
    Guid Id,
    string Code,
    Guid ClientId,
    string ClientName,
    Guid InstallationId,
    string InstallationCode,
    string InstallationName,
    VisitPurpose Purpose,
    VisitStatus Status,
    DateOnly? ScheduledDate,
    DateOnly? VisitDate,
    Guid ResponsibleWorkerId,
    string ResponsibleWorkerName,
    string Reason,
    string? Notes,
    string? Result,
    string? CancellationReason,
    IReadOnlyList<EquipmentInspectionDto> Inspections,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record EquipmentInspectionDto(
    Guid Id,
    Guid VisitId,
    Guid EquipmentId,
    string EquipmentCode,
    string EquipmentName,
    string? SerialNumber,
    InspectionResult Result,
    string? Observations,
    IReadOnlyList<InspectionMeasurementDto> Measurements,
    DateTimeOffset CreatedAt);

public sealed record InspectionMeasurementDto(
    Guid Id,
    string Name,
    decimal Value,
    string? Unit,
    string? Notes);

public sealed record CreateTechnicalVisitRequest(
    Guid InstallationId,
    VisitPurpose Purpose,
    DateOnly? ScheduledDate,
    Guid ResponsibleWorkerId,
    string Reason,
    string? Notes);

public sealed record UpdateTechnicalVisitRequest(
    VisitPurpose Purpose,
    DateOnly? ScheduledDate,
    Guid ResponsibleWorkerId,
    string Reason,
    string? Notes);

public sealed record CompleteTechnicalVisitRequest(DateOnly? VisitDate, string Result);

public sealed record CancelTechnicalVisitRequest(string Reason);

public sealed record RecordInspectionRequest(
    Guid EquipmentId,
    InspectionResult Result,
    string? Observations,
    IReadOnlyList<InspectionMeasurementRequest>? Measurements);

public sealed record InspectionMeasurementRequest(
    string Name,
    decimal Value,
    string? Unit,
    string? Notes);

public sealed class TechnicalVisitQuery : PaginationQuery
{
    public string? Search { get; set; }

    public VisitStatus? Status { get; set; }

    public VisitPurpose? Purpose { get; set; }

    public Guid? ClientId { get; set; }

    public Guid? InstallationId { get; set; }

    public Guid? ResponsibleWorkerId { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public string? SortBy { get; set; }

    public bool SortDesc { get; set; }
}
