using ChoyERP.Application.Features.Maintenance.Dtos;
using ChoyERP.Domain.Entities.Maintenance;

namespace ChoyERP.Application.Features.Maintenance;

internal static class MaintenanceMappings
{
    public static TechnicalVisitDto ToDto(this TechnicalVisit visit) =>
        new(
            visit.Id,
            visit.Code,
            visit.ClientId,
            visit.Client.Name,
            visit.InstallationId,
            visit.Installation.Code,
            visit.Installation.Name,
            visit.Purpose,
            visit.Status,
            visit.ScheduledDate,
            visit.VisitDate,
            visit.ResponsibleWorkerId,
            visit.ResponsibleWorker.FullName,
            visit.Reason,
            visit.Notes,
            visit.Result,
            visit.CancellationReason,
            visit.Inspections
                .OrderBy(inspection => inspection.CreatedAt)
                .Select(inspection => inspection.ToDto())
                .ToArray(),
            visit.CreatedAt,
            visit.UpdatedAt);

    public static EquipmentInspectionDto ToDto(this EquipmentInspection inspection) =>
        new(
            inspection.Id,
            inspection.VisitId,
            inspection.EquipmentId,
            inspection.Equipment.Code,
            inspection.Equipment.Name,
            inspection.Equipment.SerialNumber,
            inspection.Result,
            inspection.Observations,
            inspection.Measurements
                .OrderBy(measurement => measurement.Name)
                .Select(measurement => measurement.ToDto())
                .ToArray(),
            inspection.CreatedAt);

    public static InspectionMeasurementDto ToDto(this InspectionMeasurement measurement) =>
        new(
            measurement.Id,
            measurement.Name,
            measurement.Value,
            measurement.Unit,
            measurement.Notes);

    public static MaintenancePlanDto ToDto(this MaintenancePlan plan, DateOnly today) =>
        new(
            plan.Id,
            plan.Code,
            plan.ClientId,
            plan.Client.Name,
            plan.InstallationId,
            plan.Installation.Code,
            plan.Installation.Name,
            plan.EquipmentId,
            plan.Equipment?.Code,
            plan.Equipment?.Name,
            plan.Name,
            plan.Description,
            plan.Frequency,
            plan.IntervalDays,
            plan.StartDate,
            plan.NextDueDate,
            plan.EndDate,
            plan.IsActive,
            plan.IsOverdue(today),
            plan.ResponsibleWorkerId,
            plan.ResponsibleWorker.FullName,
            plan.Notes,
            plan.CreatedAt,
            plan.UpdatedAt);

    public static WorkOrderDto ToDto(this WorkOrder order, DateOnly today) =>
        new(
            order.Id,
            order.Code,
            order.Type,
            order.Status,
            order.Priority,
            order.ClientId,
            order.Client.Name,
            order.InstallationId,
            order.Installation.Code,
            order.Installation.Name,
            order.EquipmentId,
            order.Equipment?.Code,
            order.Equipment?.Name,
            order.MaintenancePlanId,
            order.MaintenancePlan?.Code,
            order.MaintenancePlan?.Name,
            order.ReportedDate,
            order.ScheduledDate,
            order.StartedDate,
            order.CompletedDate,
            order.AssignedWorkerId,
            order.AssignedWorker.FullName,
            order.Title,
            order.Description,
            order.Diagnosis,
            order.Solution,
            order.Activities,
            order.CancellationReason,
            order.Notes,
            order.IsOverdue(today),
            order.Parts
                .OrderBy(part => part.InventoryItem.Code)
                .Select(part => part.ToDto())
                .ToArray(),
            decimal.Round(
                order.Parts.Sum(part => part.TotalCost),
                2,
                MidpointRounding.AwayFromZero),
            order.CreatedAt,
            order.UpdatedAt);

    public static WorkOrderPartDto ToDto(this WorkOrderPart part) =>
        new(
            part.Id,
            part.InventoryItemId,
            part.InventoryItem.Code,
            part.InventoryItem.Name,
            part.InventoryItem.Unit,
            part.Quantity,
            part.UnitCost,
            decimal.Round(part.TotalCost, 2, MidpointRounding.AwayFromZero),
            part.Notes);
}
