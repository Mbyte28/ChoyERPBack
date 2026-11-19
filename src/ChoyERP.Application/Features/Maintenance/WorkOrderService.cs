using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Common.Extensions;
using ChoyERP.Application.Common.Interfaces;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Features.Maintenance.Dtos;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Inventory;
using ChoyERP.Domain.Entities.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.Application.Features.Maintenance;

public sealed class WorkOrderService(
    IAppDbContext db,
    IAuditService auditService,
    IDateTimeProvider clock)
{
    public async Task<PagedResult<WorkOrderDto>> GetPagedAsync(
        WorkOrderQuery query,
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

        var today = MaintenanceSupport.Today(clock);
        var orders = OrderQueryWithDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            orders = orders.Where(o =>
                o.Code.ToLower().Contains(search)
                || o.Title.ToLower().Contains(search)
                || (o.Description != null && o.Description.ToLower().Contains(search))
                || o.Client.Name.ToLower().Contains(search)
                || o.Installation.Code.ToLower().Contains(search)
                || o.Installation.Name.ToLower().Contains(search)
                || (o.Equipment != null
                    && (o.Equipment.Code.ToLower().Contains(search)
                        || o.Equipment.Name.ToLower().Contains(search)))
                || (o.MaintenancePlan != null
                    && o.MaintenancePlan.Code.ToLower().Contains(search))
                || o.AssignedWorker.FirstName.ToLower().Contains(search)
                || o.AssignedWorker.LastName.ToLower().Contains(search));
        }

        if (query.Status is not null)
        {
            orders = orders.Where(o => o.Status == query.Status);
        }

        if (query.Type is not null)
        {
            orders = orders.Where(o => o.Type == query.Type);
        }

        if (query.Priority is not null)
        {
            orders = orders.Where(o => o.Priority == query.Priority);
        }

        if (query.ClientId is not null)
        {
            orders = orders.Where(o => o.ClientId == query.ClientId);
        }

        if (query.InstallationId is not null)
        {
            orders = orders.Where(o => o.InstallationId == query.InstallationId);
        }

        if (query.EquipmentId is not null)
        {
            orders = orders.Where(o => o.EquipmentId == query.EquipmentId);
        }

        if (query.MaintenancePlanId is not null)
        {
            orders = orders.Where(o => o.MaintenancePlanId == query.MaintenancePlanId);
        }

        if (query.AssignedWorkerId is not null)
        {
            orders = orders.Where(o => o.AssignedWorkerId == query.AssignedWorkerId);
        }

        if (query.Overdue is true)
        {
            orders = orders.Where(o =>
                o.ScheduledDate != null
                && o.ScheduledDate < today
                && o.Status != WorkOrderStatus.Completed
                && o.Status != WorkOrderStatus.Cancelled);
        }

        if (query.Overdue is false)
        {
            orders = orders.Where(o =>
                o.ScheduledDate == null
                || o.ScheduledDate >= today
                || o.Status == WorkOrderStatus.Completed
                || o.Status == WorkOrderStatus.Cancelled);
        }

        if (query.FromDate is not null)
        {
            orders = orders.Where(
                o => o.ScheduledDate != null && o.ScheduledDate >= query.FromDate);
        }

        if (query.ToDate is not null)
        {
            orders = orders.Where(
                o => o.ScheduledDate != null && o.ScheduledDate <= query.ToDate);
        }

        orders = (query.SortBy?.ToLowerInvariant()) switch
        {
            "code" => query.SortDesc
                ? orders.OrderByDescending(o => o.Code)
                : orders.OrderBy(o => o.Code),
            "status" => query.SortDesc
                ? orders.OrderByDescending(o => o.Status).ThenBy(o => o.ScheduledDate)
                : orders.OrderBy(o => o.Status).ThenBy(o => o.ScheduledDate),
            "priority" => query.SortDesc
                ? orders.OrderByDescending(o => o.Priority).ThenBy(o => o.ScheduledDate)
                : orders.OrderBy(o => o.Priority).ThenBy(o => o.ScheduledDate),
            "type" => query.SortDesc
                ? orders.OrderByDescending(o => o.Type).ThenBy(o => o.ScheduledDate)
                : orders.OrderBy(o => o.Type).ThenBy(o => o.ScheduledDate),
            "clientname" => query.SortDesc
                ? orders.OrderByDescending(o => o.Client.Name)
                : orders.OrderBy(o => o.Client.Name),
            "completeddate" => query.SortDesc
                ? orders.OrderByDescending(o => o.CompletedDate)
                : orders.OrderBy(o => o.CompletedDate),
            "createdat" => query.SortDesc
                ? orders.OrderByDescending(o => o.CreatedAt)
                : orders.OrderBy(o => o.CreatedAt),
            "scheduleddate" => query.SortDesc
                ? orders.OrderByDescending(o => o.ScheduledDate).ThenByDescending(o => o.Code)
                : orders.OrderBy(o => o.ScheduledDate).ThenBy(o => o.Code),
            "reporteddate" => query.SortDesc
                ? orders.OrderByDescending(o => o.ReportedDate).ThenByDescending(o => o.Code)
                : orders.OrderBy(o => o.ReportedDate).ThenBy(o => o.Code),
            _ => orders.OrderByDescending(o => o.ReportedDate).ThenByDescending(o => o.Code),
        };

        var page = await orders.ToPagedResultAsync(query, cancellationToken);
        return new PagedResult<WorkOrderDto>(
            page.Items.Select(order => order.ToDto(today)).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalItems);
    }

    public async Task<WorkOrderDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await GetOrderOrThrowAsync(id, cancellationToken);
        return order.ToDto(MaintenanceSupport.Today(clock));
    }

    public async Task<WorkOrderDto> CreateAsync(
        CreateWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var today = MaintenanceSupport.Today(clock);

        MaintenancePlan? plan = null;
        Guid installationId;
        Guid clientId;
        Guid? equipmentId;
        Guid assignedWorkerId;

        if (request.MaintenancePlanId is not null)
        {
            plan = await db.MaintenancePlans
                .Include(p => p.Installation)
                .ThenInclude(installation => installation.Client)
                .SingleOrDefaultAsync(
                    p => p.Id == request.MaintenancePlanId, cancellationToken)
                ?? throw new NotFoundException(
                    "Plan de mantenimiento", request.MaintenancePlanId.Value);

            if (!plan.IsActive)
            {
                throw new ConflictException(
                    "El plan de mantenimiento está inactivo y no puede generar órdenes.");
            }

            if (plan.EndDate is not null && plan.EndDate < today)
            {
                throw new ConflictException(
                    "El plan de mantenimiento está vencido y no puede generar órdenes.");
            }

            if (request.Type != WorkOrderType.Preventive)
            {
                throw new ValidationAppException(new Dictionary<string, string[]>
                {
                    ["Type"] =
                    [
                        "Una orden generada desde un plan de mantenimiento debe ser preventiva.",
                    ],
                });
            }

            if (request.InstallationId is not null
                && request.InstallationId != plan.InstallationId)
            {
                throw new ConflictException(
                    "La instalación indicada no corresponde al plan de mantenimiento.");
            }

            var activeOrderExists = await db.WorkOrders.AnyAsync(
                o => o.MaintenancePlanId == plan.Id
                    && o.Status != WorkOrderStatus.Completed
                    && o.Status != WorkOrderStatus.Cancelled,
                cancellationToken);

            if (activeOrderExists)
            {
                throw new ConflictException(
                    "El plan ya tiene una orden de trabajo activa. "
                    + "Complétela o anúlela antes de generar otra.");
            }

            if (!plan.Installation.Client.IsActive)
            {
                throw new ConflictException(
                    "El cliente está inactivo y no admite nuevas órdenes de trabajo.");
            }

            installationId = plan.InstallationId;
            clientId = plan.ClientId;
            equipmentId = plan.EquipmentId ?? request.EquipmentId;
            assignedWorkerId = request.AssignedWorkerId ?? plan.ResponsibleWorkerId;
        }
        else
        {
            if (request.InstallationId is null)
            {
                throw new ValidationAppException(new Dictionary<string, string[]>
                {
                    ["InstallationId"] =
                    [
                        "La instalación es obligatoria cuando la orden no proviene de un plan.",
                    ],
                });
            }

            var installation = await MaintenanceSupport.GetActiveInstallationAsync(
                db, request.InstallationId.Value, cancellationToken);

            installationId = installation.Id;
            clientId = installation.ClientId;
            equipmentId = request.EquipmentId;
            assignedWorkerId = request.AssignedWorkerId
                ?? throw new ValidationAppException(new Dictionary<string, string[]>
                {
                    ["AssignedWorkerId"] =
                    [
                        "El trabajador responsable es obligatorio cuando la orden "
                        + "no proviene de un plan.",
                    ],
                });
        }

        if (equipmentId is not null)
        {
            await MaintenanceSupport.EnsureEquipmentAsync(
                db, equipmentId.Value, installationId, cancellationToken);
        }

        await MaintenanceSupport.EnsureActiveWorkerAsync(
            db, assignedWorkerId, cancellationToken);

        var reportedDate = request.ReportedDate ?? today;

        if (reportedDate > today)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["ReportedDate"] = ["La fecha de reporte no puede ser posterior a hoy."],
            });
        }

        if (request.ScheduledDate is not null && request.ScheduledDate < reportedDate)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["ScheduledDate"] =
                [
                    "La fecha programada no puede ser anterior a la fecha de reporte.",
                ],
            });
        }

        var order = new WorkOrder
        {
            Code = await db.WorkOrders
                .Select(o => o.Code)
                .NextSequentialCodeAsync("OT-", cancellationToken),
            Type = plan is null ? request.Type : WorkOrderType.Preventive,
            Status = request.ScheduledDate is null
                ? WorkOrderStatus.Open
                : WorkOrderStatus.Scheduled,
            Priority = request.Priority,
            ClientId = clientId,
            InstallationId = installationId,
            EquipmentId = equipmentId,
            MaintenancePlanId = plan?.Id,
            ReportedDate = reportedDate,
            ScheduledDate = request.ScheduledDate,
            AssignedWorkerId = assignedWorkerId,
            Title = request.Title.Trim(),
            Description = TrimOrNull(request.Description),
            Notes = TrimOrNull(request.Notes),
        };

        db.WorkOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "work_orders.created",
            nameof(WorkOrder),
            order.Id.ToString(),
            details:
                $"Orden: {order.Code} ({order.Type}). Título: {order.Title}. "
                + $"Instalación: {installationId}. "
                + $"Plan: {plan?.Code ?? "sin plan"}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<WorkOrderDto> CreateFromPlanAsync(
        Guid planId,
        CreatePlanWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var plan = await db.MaintenancePlans
            .Include(p => p.Installation)
            .ThenInclude(installation => installation.Client)
            .SingleOrDefaultAsync(p => p.Id == planId, cancellationToken)
            ?? throw new NotFoundException("Plan de mantenimiento", planId);

        if (!plan.IsActive)
        {
            throw new ConflictException(
                "El plan de mantenimiento está inactivo y no puede generar órdenes.");
        }

        var today = MaintenanceSupport.Today(clock);

        if (plan.EndDate is not null && plan.EndDate < today)
        {
            throw new ConflictException(
                "El plan de mantenimiento está vencido y no puede generar órdenes.");
        }

        var activeOrderExists = await db.WorkOrders.AnyAsync(
            o => o.MaintenancePlanId == plan.Id
                && o.Status != WorkOrderStatus.Completed
                && o.Status != WorkOrderStatus.Cancelled,
            cancellationToken);

        if (activeOrderExists)
        {
            throw new ConflictException(
                "El plan ya tiene una orden de trabajo activa. "
                + "Complétela o anúlela antes de generar otra.");
        }

        var createRequest = new CreateWorkOrderRequest(
            plan.Id,
            plan.InstallationId,
            plan.EquipmentId,
            WorkOrderType.Preventive,
            request.Priority ?? RequestPriority.Normal,
            request.AssignedWorkerId,
            string.IsNullOrWhiteSpace(request.Title)
                ? $"Mantenimiento preventivo: {plan.Name}"
                : request.Title.Trim(),
            string.IsNullOrWhiteSpace(request.Description)
                ? plan.Description
                : request.Description.Trim(),
            today,
            request.ScheduledDate ?? (plan.NextDueDate < today ? today : plan.NextDueDate),
            null);

        return await CreateAsync(createRequest, cancellationToken);
    }

    public async Task<WorkOrderDto> UpdateAsync(
        Guid id,
        UpdateWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderOrThrowAsync(id, cancellationToken);

        if (order.Status is not (WorkOrderStatus.Open or WorkOrderStatus.Scheduled))
        {
            throw new ConflictException(
                $"La orden está en estado '{order.Status}' y no se puede editar.");
        }

        if (order.MaintenancePlanId is not null && request.EquipmentId != order.EquipmentId)
        {
            throw new ConflictException(
                "El equipo de una orden preventiva se hereda del plan y no se puede cambiar.");
        }

        if (order.MaintenancePlanId is null && request.EquipmentId is not null)
        {
            await MaintenanceSupport.EnsureEquipmentAsync(
                db, request.EquipmentId.Value, order.InstallationId, cancellationToken);
        }

        await MaintenanceSupport.EnsureActiveWorkerAsync(
            db, request.AssignedWorkerId, cancellationToken);

        order.Title = request.Title.Trim();
        order.Description = TrimOrNull(request.Description);
        order.Priority = request.Priority;
        order.EquipmentId = order.MaintenancePlanId is null ? request.EquipmentId : order.EquipmentId;
        order.AssignedWorkerId = request.AssignedWorkerId;
        order.Notes = TrimOrNull(request.Notes);

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "work_orders.updated",
            nameof(WorkOrder),
            order.Id.ToString(),
            details: $"Orden actualizada: {order.Code} - {order.Title}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<WorkOrderDto> ScheduleAsync(
        Guid id,
        ScheduleWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderOrThrowAsync(id, cancellationToken);

        if (order.Status is not (WorkOrderStatus.Open or WorkOrderStatus.Scheduled))
        {
            throw new ConflictException(
                $"La orden está en estado '{order.Status}' y no se puede programar.");
        }

        if (request.ScheduledDate < order.ReportedDate)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["ScheduledDate"] =
                [
                    "La fecha programada no puede ser anterior a la fecha de reporte.",
                ],
            });
        }

        if (request.AssignedWorkerId is not null)
        {
            await MaintenanceSupport.EnsureActiveWorkerAsync(
                db, request.AssignedWorkerId.Value, cancellationToken);
            order.AssignedWorkerId = request.AssignedWorkerId.Value;
        }

        order.ScheduledDate = request.ScheduledDate;
        order.Status = WorkOrderStatus.Scheduled;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "work_orders.scheduled",
            nameof(WorkOrder),
            order.Id.ToString(),
            details: $"Orden programada: {order.Code}. Fecha: {order.ScheduledDate}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<WorkOrderDto> StartAsync(
        Guid id,
        StartWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderOrThrowAsync(id, cancellationToken);

        if (order.Status is not (WorkOrderStatus.Open or WorkOrderStatus.Scheduled))
        {
            throw new ConflictException(
                $"La orden está en estado '{order.Status}' y no se puede iniciar.");
        }

        var today = MaintenanceSupport.Today(clock);
        var startedDate = request.StartedDate ?? today;

        if (startedDate > today)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["StartedDate"] = ["La fecha de inicio no puede ser posterior a hoy."],
            });
        }

        if (startedDate < order.ReportedDate)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["StartedDate"] =
                [
                    "La fecha de inicio no puede ser anterior a la fecha de reporte.",
                ],
            });
        }

        order.StartedDate = startedDate;
        order.Status = WorkOrderStatus.InProgress;

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "work_orders.started",
            nameof(WorkOrder),
            order.Id.ToString(),
            details: $"Orden iniciada: {order.Code}. Fecha: {startedDate}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<WorkOrderDto> CompleteAsync(
        Guid id,
        CompleteWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderOrThrowAsync(id, cancellationToken);

        if (order.Status != WorkOrderStatus.InProgress)
        {
            throw new ConflictException(
                $"La orden está en estado '{order.Status}' y no se puede completar. "
                + "Iníciela primero para registrar la fecha de inicio.");
        }

        if (string.IsNullOrWhiteSpace(request.Diagnosis))
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["Diagnosis"] = ["El diagnóstico es obligatorio al completar la orden."],
            });
        }

        if (string.IsNullOrWhiteSpace(request.Activities))
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["Activities"] = ["Las actividades ejecutadas son obligatorias."],
            });
        }

        var today = MaintenanceSupport.Today(clock);
        var completedDate = request.CompletedDate ?? today;

        if (completedDate > today)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["CompletedDate"] = ["La fecha de finalización no puede ser posterior a hoy."],
            });
        }

        if (order.StartedDate is not null && completedDate < order.StartedDate)
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["CompletedDate"] =
                [
                    "La fecha de finalización no puede ser anterior a la fecha de inicio.",
                ],
            });
        }

        var stockErrors = ValidatePartStock(order);

        if (stockErrors.Count > 0)
        {
            throw new ConflictException(
                "No hay existencia suficiente para los repuestos de la orden: "
                + string.Join(" ", stockErrors));
        }

        var movementNumber = await NextMovementNumberAsync(cancellationToken);
        var createdMovements = new List<InventoryMovement>();

        foreach (var part in order.Parts)
        {
            var item = part.InventoryItem;
            var stockBefore = item.QuantityOnHand;
            var stockAfter = stockBefore - part.Quantity;

            part.UnitCost = item.AverageUnitCost;
            item.QuantityOnHand = stockAfter;

            var movement = new InventoryMovement
            {
                Code = $"MOV-{movementNumber++:D5}",
                ItemId = item.Id,
                Type = InventoryMovementType.Exit,
                MovementDate = completedDate,
                Quantity = part.Quantity,
                QuantityDelta = -part.Quantity,
                StockBefore = stockBefore,
                StockAfter = stockAfter,
                UnitCost = part.UnitCost,
                TotalCost = RoundMoney(-part.Quantity * part.UnitCost),
                Reason = $"Consumo en orden de trabajo {order.Code}.",
                Reference = order.Code,
                WorkOrderId = order.Id,
                Notes = part.Notes,
            };

            db.InventoryMovements.Add(movement);
            createdMovements.Add(movement);
        }

        order.CompletedDate = completedDate;
        order.Diagnosis = request.Diagnosis.Trim();
        order.Solution = TrimOrNull(request.Solution);
        order.Activities = request.Activities.Trim();
        order.Notes = TrimOrNull(request.Notes) ?? order.Notes;
        order.Status = WorkOrderStatus.Completed;

        if (order.MaintenancePlan is not null)
        {
            var plan = order.MaintenancePlan;

            plan.NextDueDate = MaintenanceSupport.NextDueDate(
                plan.NextDueDate,
                plan.Frequency,
                plan.IntervalDays,
                completedDate);

            if (plan.EndDate is not null && plan.NextDueDate > plan.EndDate)
            {
                plan.IsActive = false;
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "work_orders.completed",
            nameof(WorkOrder),
            order.Id.ToString(),
            details:
                $"Orden completada: {order.Code}. Fecha: {completedDate}. "
                + $"Repuestos: {order.Parts.Count}. "
                + $"Plan: {order.MaintenancePlan?.Code ?? "sin plan"}.",
            cancellationToken: cancellationToken);

        foreach (var movement in createdMovements)
        {
            await auditService.LogAsync(
                "inventory.movements.created",
                nameof(InventoryMovement),
                movement.Id.ToString(),
                details:
                    $"Salida {movement.Code} del artículo {movement.ItemId} por la orden "
                    + $"{order.Code}: {movement.StockBefore} -> {movement.StockAfter}.",
                cancellationToken: cancellationToken);
        }

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<WorkOrderDto> CancelAsync(
        Guid id,
        CancelWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderOrThrowAsync(id, cancellationToken);

        if (order.IsFinal)
        {
            throw new ConflictException(
                $"La orden está en estado '{order.Status}' y no se puede anular.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new ValidationAppException(new Dictionary<string, string[]>
            {
                ["Reason"] = ["El motivo de anulación es obligatorio."],
            });
        }

        order.Status = WorkOrderStatus.Cancelled;
        order.CancellationReason = request.Reason.Trim();

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "work_orders.cancelled",
            nameof(WorkOrder),
            order.Id.ToString(),
            details:
                $"Orden anulada: {order.Code}. Motivo: {order.CancellationReason}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<WorkOrderDto> AddPartAsync(
        Guid id,
        AddWorkOrderPartRequest request,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderOrThrowAsync(id, cancellationToken);

        if (order.IsFinal)
        {
            throw new ConflictException(
                $"La orden está en estado '{order.Status}' y no admite repuestos.");
        }

        var item = await db.InventoryItems
            .SingleOrDefaultAsync(i => i.Id == request.InventoryItemId, cancellationToken)
            ?? throw new NotFoundException("Artículo de almacén", request.InventoryItemId);

        if (!item.IsActive)
        {
            throw new ConflictException(
                $"El artículo '{item.Code} - {item.Name}' está inactivo.");
        }

        var alreadyAdded = order.Parts.Any(part => part.InventoryItemId == item.Id);

        if (alreadyAdded)
        {
            throw new ConflictException(
                "El artículo ya está registrado en la orden. "
                + "Quite la línea y vuelva a agregarla con la cantidad correcta.");
        }

        var part = new WorkOrderPart
        {
            WorkOrderId = order.Id,
            InventoryItemId = item.Id,
            Quantity = request.Quantity,
            UnitCost = item.AverageUnitCost,
            Notes = TrimOrNull(request.Notes),
        };

        db.WorkOrderParts.Add(part);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "work_orders.part_added",
            nameof(WorkOrderPart),
            part.Id.ToString(),
            details:
                $"Orden {order.Code}: repuesto {item.Code} - {item.Name}, "
                + $"cantidad {part.Quantity}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<WorkOrderDto> RemovePartAsync(
        Guid id,
        Guid partId,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderOrThrowAsync(id, cancellationToken);

        if (order.IsFinal)
        {
            throw new ConflictException(
                $"La orden está en estado '{order.Status}' y no admite cambios de repuestos.");
        }

        var part = order.Parts.SingleOrDefault(p => p.Id == partId)
            ?? throw new NotFoundException("Repuesto de la orden", partId);

        db.WorkOrderParts.Remove(part);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "work_orders.part_removed",
            nameof(WorkOrderPart),
            part.Id.ToString(),
            details: $"Orden {order.Code}: se retiró el repuesto {part.InventoryItemId}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    private static List<string> ValidatePartStock(WorkOrder order)
    {
        var errors = new List<string>();

        foreach (var part in order.Parts)
        {
            var item = part.InventoryItem;

            if (!item.IsActive)
            {
                errors.Add($"El artículo '{item.Code} - {item.Name}' está inactivo.");
                continue;
            }

            if (part.Quantity > item.QuantityOnHand)
            {
                errors.Add(
                    $"'{item.Code} - {item.Name}': disponible {item.QuantityOnHand} "
                    + $"{item.Unit}, requerido {part.Quantity} {item.Unit}.");
            }
        }

        return errors;
    }

    private async Task<int> NextMovementNumberAsync(CancellationToken cancellationToken)
    {
        const string prefix = "MOV-";

        var lastCode = await db.InventoryMovements
            .Select(m => m.Code)
            .Where(code => code.StartsWith(prefix))
            .OrderByDescending(code => code)
            .FirstOrDefaultAsync(cancellationToken);

        return lastCode is not null && int.TryParse(lastCode[prefix.Length..], out var parsed)
            ? parsed + 1
            : 1;
    }

    private IQueryable<WorkOrder> OrderQueryWithDetails() =>
        db.WorkOrders
            .Include(o => o.Client)
            .Include(o => o.Installation)
            .Include(o => o.Equipment)
            .Include(o => o.MaintenancePlan)
            .Include(o => o.AssignedWorker)
            .Include(o => o.Parts)
                .ThenInclude(part => part.InventoryItem);

    private async Task<WorkOrder> GetOrderOrThrowAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await OrderQueryWithDetails()
            .SingleOrDefaultAsync(o => o.Id == id, cancellationToken)
        ?? throw new NotFoundException("Orden de trabajo", id);

    private static decimal RoundMoney(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
