using ChoyERP.Application.Common.Models;
using ChoyERP.Domain.Entities.Maintenance;

namespace ChoyERP.Application.Features.Maintenance.Dtos;

public sealed record MaintenancePlanDto(
    Guid Id,
    string Code,
    Guid ClientId,
    string ClientName,
    Guid InstallationId,
    string InstallationCode,
    string InstallationName,
    Guid? EquipmentId,
    string? EquipmentCode,
    string? EquipmentName,
    string Name,
    string? Description,
    MaintenanceFrequency Frequency,
    int? IntervalDays,
    DateOnly StartDate,
    DateOnly NextDueDate,
    DateOnly? EndDate,
    bool IsActive,
    bool IsOverdue,
    Guid ResponsibleWorkerId,
    string ResponsibleWorkerName,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateMaintenancePlanRequest(
    Guid InstallationId,
    Guid? EquipmentId,
    string Name,
    string? Description,
    MaintenanceFrequency Frequency,
    int? IntervalDays,
    DateOnly StartDate,
    DateOnly? NextDueDate,
    DateOnly? EndDate,
    Guid ResponsibleWorkerId,
    string? Notes);

public sealed record UpdateMaintenancePlanRequest(
    Guid? EquipmentId,
    string Name,
    string? Description,
    MaintenanceFrequency Frequency,
    int? IntervalDays,
    DateOnly StartDate,
    DateOnly? NextDueDate,
    DateOnly? EndDate,
    Guid ResponsibleWorkerId,
    string? Notes);

public sealed record SetMaintenancePlanStatusRequest(bool IsActive);

public sealed class MaintenancePlanQuery : PaginationQuery
{
    public string? Search { get; set; }

    public bool? IsActive { get; set; }

    public MaintenanceFrequency? Frequency { get; set; }

    public Guid? ClientId { get; set; }

    public Guid? InstallationId { get; set; }

    public Guid? EquipmentId { get; set; }

    /// <summary>Si es verdadero, solo planes activos con próxima fecha vencida.</summary>
    public bool? Overdue { get; set; }

    public DateOnly? DueFrom { get; set; }

    public DateOnly? DueTo { get; set; }

    public string? SortBy { get; set; }

    public bool SortDesc { get; set; }
}
