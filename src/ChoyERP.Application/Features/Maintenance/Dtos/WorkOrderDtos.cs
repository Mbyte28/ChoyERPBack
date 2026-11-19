using ChoyERP.Application.Common.Models;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Inventory;
using ChoyERP.Domain.Entities.Maintenance;

namespace ChoyERP.Application.Features.Maintenance.Dtos;

public sealed record WorkOrderPartDto(
    Guid Id,
    Guid InventoryItemId,
    string ItemCode,
    string ItemName,
    InventoryUnit Unit,
    decimal Quantity,
    decimal UnitCost,
    decimal TotalCost,
    string? Notes);

public sealed record WorkOrderDto(
    Guid Id,
    string Code,
    WorkOrderType Type,
    WorkOrderStatus Status,
    RequestPriority Priority,
    Guid ClientId,
    string ClientName,
    Guid InstallationId,
    string InstallationCode,
    string InstallationName,
    Guid? EquipmentId,
    string? EquipmentCode,
    string? EquipmentName,
    Guid? MaintenancePlanId,
    string? MaintenancePlanCode,
    string? MaintenancePlanName,
    DateOnly ReportedDate,
    DateOnly? ScheduledDate,
    DateOnly? StartedDate,
    DateOnly? CompletedDate,
    Guid AssignedWorkerId,
    string AssignedWorkerName,
    string Title,
    string? Description,
    string? Diagnosis,
    string? Solution,
    string? Activities,
    string? CancellationReason,
    string? Notes,
    bool IsOverdue,
    IReadOnlyList<WorkOrderPartDto> Parts,
    decimal PartsCost,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateWorkOrderRequest(
    Guid? MaintenancePlanId,
    Guid? InstallationId,
    Guid? EquipmentId,
    WorkOrderType Type,
    RequestPriority Priority,
    Guid? AssignedWorkerId,
    string Title,
    string? Description,
    DateOnly? ReportedDate,
    DateOnly? ScheduledDate,
    string? Notes);

public sealed record CreatePlanWorkOrderRequest(
    DateOnly? ScheduledDate,
    Guid? AssignedWorkerId,
    RequestPriority? Priority,
    string? Title,
    string? Description);

public sealed record UpdateWorkOrderRequest(
    string Title,
    string? Description,
    RequestPriority Priority,
    Guid? EquipmentId,
    Guid AssignedWorkerId,
    string? Notes);

public sealed record ScheduleWorkOrderRequest(DateOnly ScheduledDate, Guid? AssignedWorkerId);

public sealed record StartWorkOrderRequest(DateOnly? StartedDate);

public sealed record CompleteWorkOrderRequest(
    DateOnly? CompletedDate,
    string Diagnosis,
    string? Solution,
    string Activities,
    string? Notes);

public sealed record CancelWorkOrderRequest(string Reason);

public sealed record AddWorkOrderPartRequest(
    Guid InventoryItemId,
    decimal Quantity,
    string? Notes);

public sealed class WorkOrderQuery : PaginationQuery
{
    public string? Search { get; set; }

    public WorkOrderStatus? Status { get; set; }

    public WorkOrderType? Type { get; set; }

    public RequestPriority? Priority { get; set; }

    public Guid? ClientId { get; set; }

    public Guid? InstallationId { get; set; }

    public Guid? EquipmentId { get; set; }

    public Guid? MaintenancePlanId { get; set; }

    public Guid? AssignedWorkerId { get; set; }

    /// <summary>Si es verdadero, solo órdenes abiertas con fecha programada vencida.</summary>
    public bool? Overdue { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public string? SortBy { get; set; }

    public bool SortDesc { get; set; }
}
