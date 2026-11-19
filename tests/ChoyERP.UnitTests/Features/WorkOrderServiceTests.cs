using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Features.Maintenance;
using ChoyERP.Application.Features.Maintenance.Dtos;
using ChoyERP.Application.Features.Maintenance.Validators;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Equipment;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Inventory;
using ChoyERP.Domain.Entities.Maintenance;
using ChoyERP.Domain.Entities.Workers;
using ChoyERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.UnitTests.Features;

public sealed class WorkOrderServiceTests
{
    private static WorkOrderService NewService(
        AppDbContext db,
        FakeAuditService audit,
        FixedDateTimeProvider clock) =>
        new(db, audit, clock);

    private static async Task<Client> AddClientAsync(
        AppDbContext db,
        string code = "CLI-00001",
        bool isActive = true)
    {
        var client = new Client
        {
            Code = code,
            Name = $"Cliente {code}",
            IsActive = isActive,
        };

        db.Clients.Add(client);
        await db.SaveChangesAsync();
        return client;
    }

    private static async Task<Worker> AddWorkerAsync(
        AppDbContext db,
        string document = "12345678",
        bool isActive = true)
    {
        var worker = new Worker
        {
            FirstName = "Luis",
            LastName = "Paredes",
            DocumentNumber = document,
            IsActive = isActive,
        };

        db.Workers.Add(worker);
        await db.SaveChangesAsync();
        return worker;
    }

    private static async Task<Installation> AddInstallationAsync(
        AppDbContext db,
        Client client,
        string code = "INS-00001")
    {
        var installation = new Installation
        {
            Code = code,
            ClientId = client.Id,
            Client = client,
            Name = $"Sala de máquinas {code}",
            Status = InstallationStatus.Completed,
            CompletedDate = new DateOnly(2026, 11, 1),
        };

        db.Installations.Add(installation);
        await db.SaveChangesAsync();
        return installation;
    }

    private static async Task<(InstalledEquipment Equipment, InventoryItem Item)>
        AddEquipmentAsync(
            AppDbContext db,
            Client client,
            Installation installation,
            string code = "EQP-00001",
            EquipmentStatus status = EquipmentStatus.Operational)
    {
        var item = new InventoryItem
        {
            Code = $"ART-{code}",
            Name = "Compresor",
            Category = InventoryCategory.Equipment,
            Unit = InventoryUnit.Unit,
            QuantityOnHand = 1m,
            AverageUnitCost = 100m,
            MinimumStock = 0m,
            IsActive = true,
        };

        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();

        var equipment = new InstalledEquipment
        {
            Code = code,
            ClientId = client.Id,
            Client = client,
            InstallationId = installation.Id,
            Installation = installation,
            InventoryItemId = item.Id,
            InventoryItem = item,
            Name = "Compresor principal",
            SerialNumber = $"SN-{code}",
            InstalledDate = new DateOnly(2026, 11, 1),
            Status = status,
        };

        db.InstalledEquipment.Add(equipment);
        await db.SaveChangesAsync();
        return (equipment, item);
    }

    private static async Task<InventoryItem> AddPartItemAsync(
        AppDbContext db,
        string code = "REP-00001",
        string name = "Filtro secador",
        decimal quantityOnHand = 10m,
        decimal unitCost = 12.5m,
        bool isActive = true)
    {
        var item = new InventoryItem
        {
            Code = code,
            Name = name,
            Category = InventoryCategory.Spare,
            Unit = InventoryUnit.Unit,
            QuantityOnHand = quantityOnHand,
            AverageUnitCost = unitCost,
            MinimumStock = 2m,
            IsActive = isActive,
        };

        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    private static async Task<MaintenancePlan> AddPlanAsync(
        AppDbContext db,
        Client client,
        Installation installation,
        Worker worker,
        InstalledEquipment? equipment = null,
        string code = "MNT-00001",
        string name = "Plan preventivo mensual",
        string? description = "Revisión del sistema",
        MaintenanceFrequency frequency = MaintenanceFrequency.Monthly,
        DateOnly? nextDueDate = null,
        DateOnly? endDate = null,
        bool isActive = true)
    {
        var plan = new MaintenancePlan
        {
            Code = code,
            ClientId = client.Id,
            Client = client,
            InstallationId = installation.Id,
            Installation = installation,
            EquipmentId = equipment?.Id,
            Equipment = equipment,
            Name = name,
            Description = description,
            Frequency = frequency,
            StartDate = new DateOnly(2026, 10, 1),
            NextDueDate = nextDueDate ?? new DateOnly(2026, 11, 20),
            EndDate = endDate,
            IsActive = isActive,
            ResponsibleWorkerId = worker.Id,
            ResponsibleWorker = worker,
        };

        db.MaintenancePlans.Add(plan);
        await db.SaveChangesAsync();
        return plan;
    }

    private static CreateWorkOrderRequest OrderRequest(
        Installation installation,
        Worker worker,
        Guid? equipmentId = null,
        WorkOrderType type = WorkOrderType.Corrective,
        RequestPriority priority = RequestPriority.High,
        string title = "  Fuga de refrigerante  ",
        string? description = "  El equipo no enfría  ",
        DateOnly? reportedDate = null,
        DateOnly? scheduledDate = null,
        string? notes = "  Atender en horario de planta  ") =>
        new(
            null,
            installation.Id,
            equipmentId,
            type,
            priority,
            worker.Id,
            title,
            description,
            reportedDate,
            scheduledDate,
            notes);

    private static CreateWorkOrderRequest PlanOrderRequest(
        MaintenancePlan plan,
        Guid? installationId = null,
        WorkOrderType type = WorkOrderType.Preventive,
        Guid? assignedWorkerId = null,
        string title = "  Preventivo programado  ",
        DateOnly? scheduledDate = null) =>
        new(
            plan.Id,
            installationId,
            null,
            type,
            RequestPriority.Normal,
            assignedWorkerId,
            title,
            null,
            null,
            scheduledDate,
            null);

    [Fact]
    public async Task CreateOrder_FromInstallation_GeneratesCodeAndStartsOpen()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var (equipment, _) = await AddEquipmentAsync(db, client, installation);

        var order = await service.CreateAsync(
            OrderRequest(installation, worker, equipment.Id),
            CancellationToken.None);

        Assert.Equal("OT-00001", order.Code);
        Assert.Equal(WorkOrderType.Corrective, order.Type);
        Assert.Equal(WorkOrderStatus.Open, order.Status);
        Assert.Equal(RequestPriority.High, order.Priority);
        Assert.Equal(client.Id, order.ClientId);
        Assert.Equal(client.Name, order.ClientName);
        Assert.Equal(installation.Id, order.InstallationId);
        Assert.Equal(installation.Code, order.InstallationCode);
        Assert.Equal(equipment.Id, order.EquipmentId);
        Assert.Equal(equipment.Code, order.EquipmentCode);
        Assert.Null(order.MaintenancePlanId);
        Assert.Equal(new DateOnly(2026, 11, 12), order.ReportedDate);
        Assert.Null(order.ScheduledDate);
        Assert.Equal(worker.Id, order.AssignedWorkerId);
        Assert.Equal("Luis Paredes", order.AssignedWorkerName);
        Assert.Equal("Fuga de refrigerante", order.Title);
        Assert.Equal("El equipo no enfría", order.Description);
        Assert.Equal("Atender en horario de planta", order.Notes);
        Assert.Empty(order.Parts);
        Assert.Contains("work_orders.created", audit.Actions);

        var scheduled = await service.CreateAsync(
            OrderRequest(
                installation,
                worker,
                type: WorkOrderType.Preventive,
                priority: RequestPriority.Normal,
                title: "  Limpieza de filtros  ",
                scheduledDate: new DateOnly(2026, 11, 15)),
            CancellationToken.None);

        Assert.Equal(WorkOrderStatus.Scheduled, scheduled.Status);
        Assert.Equal(new DateOnly(2026, 11, 15), scheduled.ScheduledDate);
    }

    [Fact]
    public async Task CreateOrder_RequiresInstallationAndWorkerWithoutPlan()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var noInstallation = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                new CreateWorkOrderRequest(
                    null,
                    null,
                    null,
                    WorkOrderType.Corrective,
                    RequestPriority.Normal,
                    null,
                    "Título",
                    null,
                    null,
                    null,
                    null),
                CancellationToken.None));
        Assert.True(noInstallation.Errors.ContainsKey("InstallationId"));

        var noWorker = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                new CreateWorkOrderRequest(
                    null,
                    installation.Id,
                    null,
                    WorkOrderType.Corrective,
                    RequestPriority.Normal,
                    null,
                    "Título",
                    null,
                    null,
                    null,
                    null),
                CancellationToken.None));
        Assert.True(noWorker.Errors.ContainsKey("AssignedWorkerId"));

        var futureReport = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                OrderRequest(
                    installation,
                    worker,
                    reportedDate: new DateOnly(2026, 11, 13)),
                CancellationToken.None));
        Assert.True(futureReport.Errors.ContainsKey("ReportedDate"));

        var scheduleBeforeReport = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                OrderRequest(
                    installation,
                    worker,
                    reportedDate: new DateOnly(2026, 11, 10),
                    scheduledDate: new DateOnly(2026, 11, 9)),
                CancellationToken.None));
        Assert.True(scheduleBeforeReport.Errors.ContainsKey("ScheduledDate"));
    }

    [Fact]
    public async Task CreateOrder_RejectsInactiveClientEquipmentFromAnotherInstallationOrRetired()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var inactiveClient = await AddClientAsync(db, "CLI-00001", isActive: false);
        var worker = await AddWorkerAsync(db);
        var inactiveInstallation = await AddInstallationAsync(db, inactiveClient);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                OrderRequest(inactiveInstallation, worker),
                CancellationToken.None));

        var client = await AddClientAsync(db, "CLI-00002");
        var installation = await AddInstallationAsync(db, client, "INS-00002");
        var otherInstallation = await AddInstallationAsync(db, client, "INS-00003");
        var (foreignEquipment, _) = await AddEquipmentAsync(
            db, client, otherInstallation, "EQP-00002");
        var (retiredEquipment, _) = await AddEquipmentAsync(
            db, client, installation, "EQP-00003", EquipmentStatus.Retired);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                OrderRequest(installation, worker, foreignEquipment.Id),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                OrderRequest(installation, worker, retiredEquipment.Id),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrder_FromPlan_InheritsTargetAndRejectsInvalidState()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var (equipment, _) = await AddEquipmentAsync(db, client, installation);
        var plan = await AddPlanAsync(db, client, installation, worker, equipment);

        var order = await service.CreateAsync(
            PlanOrderRequest(plan),
            CancellationToken.None);

        Assert.Equal(WorkOrderType.Preventive, order.Type);
        Assert.Equal(plan.Id, order.MaintenancePlanId);
        Assert.Equal(plan.Code, order.MaintenancePlanCode);
        Assert.Equal(plan.Name, order.MaintenancePlanName);
        Assert.Equal(installation.Id, order.InstallationId);
        Assert.Equal(equipment.Id, order.EquipmentId);
        Assert.Equal(worker.Id, order.AssignedWorkerId);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                PlanOrderRequest(plan),
                CancellationToken.None));

        var correctivePlan = await AddPlanAsync(
            db, client, installation, worker, code: "MNT-00002");

        var notPreventive = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                PlanOrderRequest(correctivePlan, type: WorkOrderType.Corrective),
                CancellationToken.None));
        Assert.True(notPreventive.Errors.ContainsKey("Type"));

        var otherInstallation = await AddInstallationAsync(db, client, "INS-00002");

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                PlanOrderRequest(correctivePlan, installationId: otherInstallation.Id),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrder_FromPlan_RejectsInactiveOrExpiredPlan()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var inactivePlan = await AddPlanAsync(
            db, client, installation, worker, code: "MNT-00001", isActive: false);
        var expiredPlan = await AddPlanAsync(
            db,
            client,
            installation,
            worker,
            code: "MNT-00002",
            nextDueDate: new DateOnly(2026, 10, 1),
            endDate: new DateOnly(2026, 10, 31));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                PlanOrderRequest(inactivePlan),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                PlanOrderRequest(expiredPlan),
                CancellationToken.None));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.CreateAsync(
                new CreateWorkOrderRequest(
                    Guid.NewGuid(),
                    null,
                    null,
                    WorkOrderType.Preventive,
                    RequestPriority.Normal,
                    null,
                    "Título",
                    null,
                    null,
                    null,
                    null),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateFromPlan_UsesPlanDefaultsAndCompletesFullFlow()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var (equipment, _) = await AddEquipmentAsync(db, client, installation);
        var firstPart = await AddPartItemAsync(db);
        var secondPart = await AddPartItemAsync(
            db, "REP-00002", "Correa de transmisión", 5m, 4m);

        var plan = await AddPlanAsync(
            db,
            client,
            installation,
            worker,
            equipment,
            nextDueDate: new DateOnly(2026, 11, 20));

        var order = await service.CreateFromPlanAsync(
            plan.Id,
            new CreatePlanWorkOrderRequest(null, null, null, null, null),
            CancellationToken.None);

        Assert.Equal("OT-00001", order.Code);
        Assert.Equal(WorkOrderStatus.Scheduled, order.Status);
        Assert.Equal($"Mantenimiento preventivo: {plan.Name}", order.Title);
        Assert.Equal(plan.Description, order.Description);
        Assert.Equal(new DateOnly(2026, 11, 20), order.ScheduledDate);
        Assert.Equal(worker.Id, order.AssignedWorkerId);
        Assert.Equal(RequestPriority.Normal, order.Priority);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateFromPlanAsync(
                plan.Id,
                new CreatePlanWorkOrderRequest(null, null, null, null, null),
                CancellationToken.None));

        var withParts = await service.AddPartAsync(
            order.Id,
            new AddWorkOrderPartRequest(firstPart.Id, 4m, "  Cambio completo  "),
            CancellationToken.None);

        var part = Assert.Single(withParts.Parts);
        Assert.Equal(firstPart.Code, part.ItemCode);
        Assert.Equal(4m, part.Quantity);
        Assert.Equal(12.5m, part.UnitCost);
        Assert.Equal(50m, part.TotalCost);
        Assert.Equal("Cambio completo", part.Notes);

        var withBothParts = await service.AddPartAsync(
            order.Id,
            new AddWorkOrderPartRequest(secondPart.Id, 2m, null),
            CancellationToken.None);
        Assert.Equal(2, withBothParts.Parts.Count);
        Assert.Equal(58m, withBothParts.PartsCost);

        var itemBefore = await db.InventoryItems.SingleAsync(i => i.Id == firstPart.Id);
        Assert.Equal(10m, itemBefore.QuantityOnHand);

        var started = await service.StartAsync(
            order.Id,
            new StartWorkOrderRequest(null),
            CancellationToken.None);
        Assert.Equal(WorkOrderStatus.InProgress, started.Status);
        Assert.Equal(new DateOnly(2026, 11, 12), started.StartedDate);
        Assert.Contains("work_orders.started", audit.Actions);

        var completed = await service.CompleteAsync(
            order.Id,
            new CompleteWorkOrderRequest(
                new DateOnly(2026, 11, 12),
                "  Filtro saturado  ",
                "  Se reemplazó el filtro  ",
                "  Cambio de filtro y tensado de correa  ",
                "  Equipo operativo  "),
            CancellationToken.None);

        Assert.Equal(WorkOrderStatus.Completed, completed.Status);
        Assert.Equal(new DateOnly(2026, 11, 12), completed.CompletedDate);
        Assert.Equal("Filtro saturado", completed.Diagnosis);
        Assert.Equal("Se reemplazó el filtro", completed.Solution);
        Assert.Equal("Cambio de filtro y tensado de correa", completed.Activities);
        Assert.Equal("Equipo operativo", completed.Notes);
        Assert.Equal(58m, completed.PartsCost);
        Assert.Contains("work_orders.completed", audit.Actions);

        var itemAfter = await db.InventoryItems.SingleAsync(i => i.Id == firstPart.Id);
        Assert.Equal(6m, itemAfter.QuantityOnHand);

        var secondItemAfter
            = await db.InventoryItems.SingleAsync(i => i.Id == secondPart.Id);
        Assert.Equal(3m, secondItemAfter.QuantityOnHand);

        var movements = await db.InventoryMovements
            .Where(m => m.WorkOrderId == order.Id)
            .OrderBy(m => m.Code)
            .ToListAsync();

        Assert.Equal(2, movements.Count);
        Assert.Equal(
            new[] { "MOV-00001", "MOV-00002" },
            movements.Select(m => m.Code).ToArray());

        var filterMovement = movements.Single(m => m.ItemId == firstPart.Id);
        Assert.Equal(InventoryMovementType.Exit, filterMovement.Type);
        Assert.Equal(new DateOnly(2026, 11, 12), filterMovement.MovementDate);
        Assert.Equal(4m, filterMovement.Quantity);
        Assert.Equal(-4m, filterMovement.QuantityDelta);
        Assert.Equal(10m, filterMovement.StockBefore);
        Assert.Equal(6m, filterMovement.StockAfter);
        Assert.Equal(12.5m, filterMovement.UnitCost);
        Assert.Equal(-50m, filterMovement.TotalCost);
        Assert.Equal(order.Code, filterMovement.Reference);
        Assert.Contains(order.Code, filterMovement.Reason);
        Assert.Contains("inventory.movements.created", audit.Actions);

        var updatedPlan = await db.MaintenancePlans.SingleAsync(p => p.Id == plan.Id);
        Assert.Equal(new DateOnly(2026, 12, 20), updatedPlan.NextDueDate);
        Assert.True(updatedPlan.IsActive);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.AddPartAsync(
                order.Id,
                new AddWorkOrderPartRequest(firstPart.Id, 1m, null),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CompleteAsync(
                order.Id,
                new CompleteWorkOrderRequest(
                    null, "Diagnóstico", null, "Actividades", null),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CancelAsync(
                order.Id,
                new CancelWorkOrderRequest("Ya no aplica"),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateFromPlan_SchedulesOverduePlanForToday()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var plan = await AddPlanAsync(
            db,
            client,
            installation,
            worker,
            nextDueDate: new DateOnly(2026, 10, 1));

        var order = await service.CreateFromPlanAsync(
            plan.Id,
            new CreatePlanWorkOrderRequest(null, null, null, null, null),
            CancellationToken.None);

        Assert.Equal(WorkOrderStatus.Scheduled, order.Status);
        Assert.Equal(new DateOnly(2026, 11, 12), order.ScheduledDate);
        Assert.Equal(new DateOnly(2026, 11, 12), order.ReportedDate);
    }

    [Fact]
    public async Task CompleteOrder_RejectsInsufficientStockAndKeepsInventoryUntouched()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var item = await AddPartItemAsync(db, quantityOnHand: 3m);

        var order = await service.CreateAsync(
            OrderRequest(installation, worker),
            CancellationToken.None);

        await service.AddPartAsync(
            order.Id,
            new AddWorkOrderPartRequest(item.Id, 4m, null),
            CancellationToken.None);

        await service.StartAsync(
            order.Id,
            new StartWorkOrderRequest(null),
            CancellationToken.None);

        var conflict = await Assert.ThrowsAsync<ConflictException>(() =>
            service.CompleteAsync(
                order.Id,
                new CompleteWorkOrderRequest(
                    null, "Diagnóstico", null, "Actividades", null),
                CancellationToken.None));
        Assert.Contains(item.Code, conflict.Message);

        var stored = await service.GetByIdAsync(order.Id, CancellationToken.None);
        Assert.Equal(WorkOrderStatus.InProgress, stored.Status);
        Assert.Null(stored.CompletedDate);

        var storedItem = await db.InventoryItems.SingleAsync(i => i.Id == item.Id);
        Assert.Equal(3m, storedItem.QuantityOnHand);
        Assert.Empty(await db.InventoryMovements.ToListAsync());
    }

    [Fact]
    public async Task AddPart_RejectsInactiveDuplicateAndUnknownItems()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var item = await AddPartItemAsync(db);
        var inactiveItem = await AddPartItemAsync(
            db, "REP-00002", "Correa", 5m, 4m, isActive: false);

        var order = await service.CreateAsync(
            OrderRequest(installation, worker),
            CancellationToken.None);

        await service.AddPartAsync(
            order.Id,
            new AddWorkOrderPartRequest(item.Id, 1m, null),
            CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.AddPartAsync(
                order.Id,
                new AddWorkOrderPartRequest(item.Id, 2m, null),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.AddPartAsync(
                order.Id,
                new AddWorkOrderPartRequest(inactiveItem.Id, 1m, null),
                CancellationToken.None));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.AddPartAsync(
                order.Id,
                new AddWorkOrderPartRequest(Guid.NewGuid(), 1m, null),
                CancellationToken.None));

        var withPart = await service.GetByIdAsync(order.Id, CancellationToken.None);
        var partId = Assert.Single(withPart.Parts).Id;

        var removed = await service.RemovePartAsync(
            order.Id,
            partId,
            CancellationToken.None);
        Assert.Empty(removed.Parts);
        Assert.Contains("work_orders.part_removed", audit.Actions);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.RemovePartAsync(order.Id, partId, CancellationToken.None));
    }

    [Fact]
    public async Task Lifecycle_EnforcesDatesAndRequiredCompletionData()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var order = await service.CreateAsync(
            OrderRequest(
                installation,
                worker,
                reportedDate: new DateOnly(2026, 11, 1)),
            CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CompleteAsync(
                order.Id,
                new CompleteWorkOrderRequest(
                    null, "Diagnóstico", null, "Actividades", null),
                CancellationToken.None));

        var futureStart = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.StartAsync(
                order.Id,
                new StartWorkOrderRequest(new DateOnly(2026, 11, 13)),
                CancellationToken.None));
        Assert.True(futureStart.Errors.ContainsKey("StartedDate"));

        var startBeforeReport = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.StartAsync(
                order.Id,
                new StartWorkOrderRequest(new DateOnly(2026, 10, 31)),
                CancellationToken.None));
        Assert.True(startBeforeReport.Errors.ContainsKey("StartedDate"));

        var started = await service.StartAsync(
            order.Id,
            new StartWorkOrderRequest(new DateOnly(2026, 11, 5)),
            CancellationToken.None);
        Assert.Equal(WorkOrderStatus.InProgress, started.Status);

        var missingDiagnosis = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CompleteAsync(
                order.Id,
                new CompleteWorkOrderRequest(
                    null, "   ", null, "Actividades", null),
                CancellationToken.None));
        Assert.True(missingDiagnosis.Errors.ContainsKey("Diagnosis"));

        var missingActivities = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CompleteAsync(
                order.Id,
                new CompleteWorkOrderRequest(
                    null, "Diagnóstico", null, "   ", null),
                CancellationToken.None));
        Assert.True(missingActivities.Errors.ContainsKey("Activities"));

        var futureCompletion = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CompleteAsync(
                order.Id,
                new CompleteWorkOrderRequest(
                    new DateOnly(2026, 11, 13),
                    "Diagnóstico",
                    null,
                    "Actividades",
                    null),
                CancellationToken.None));
        Assert.True(futureCompletion.Errors.ContainsKey("CompletedDate"));

        var completionBeforeStart = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CompleteAsync(
                order.Id,
                new CompleteWorkOrderRequest(
                    new DateOnly(2026, 11, 4),
                    "Diagnóstico",
                    null,
                    "Actividades",
                    null),
                CancellationToken.None));
        Assert.True(completionBeforeStart.Errors.ContainsKey("CompletedDate"));

        var completed = await service.CompleteAsync(
            order.Id,
            new CompleteWorkOrderRequest(
                new DateOnly(2026, 11, 5),
                "Diagnóstico",
                null,
                "Actividades",
                null),
            CancellationToken.None);

        Assert.Equal(WorkOrderStatus.Completed, completed.Status);
        Assert.Equal(new DateOnly(2026, 11, 5), completed.CompletedDate);

        var reopened = await Assert.ThrowsAsync<ConflictException>(() =>
            service.ScheduleAsync(
                order.Id,
                new ScheduleWorkOrderRequest(new DateOnly(2026, 11, 20), null),
                CancellationToken.None));
        Assert.Contains("Completed", reopened.Message);
    }

    [Fact]
    public async Task ScheduleAndStart_UpdateOrderAndReassignWorker()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var otherWorker = await AddWorkerAsync(db, "87654321");
        var inactiveWorker = await AddWorkerAsync(db, "11112222", isActive: false);
        var installation = await AddInstallationAsync(db, client);

        var order = await service.CreateAsync(
            OrderRequest(installation, worker),
            CancellationToken.None);

        var scheduled = await service.ScheduleAsync(
            order.Id,
            new ScheduleWorkOrderRequest(new DateOnly(2026, 11, 20), otherWorker.Id),
            CancellationToken.None);

        Assert.Equal(WorkOrderStatus.Scheduled, scheduled.Status);
        Assert.Equal(new DateOnly(2026, 11, 20), scheduled.ScheduledDate);
        Assert.Equal(otherWorker.Id, scheduled.AssignedWorkerId);
        Assert.Contains("work_orders.scheduled", audit.Actions);

        var beforeReport = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.ScheduleAsync(
                order.Id,
                new ScheduleWorkOrderRequest(new DateOnly(2026, 11, 1), null),
                CancellationToken.None));
        Assert.True(beforeReport.Errors.ContainsKey("ScheduledDate"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.ScheduleAsync(
                order.Id,
                new ScheduleWorkOrderRequest(new DateOnly(2026, 11, 20), inactiveWorker.Id),
                CancellationToken.None));

        var started = await service.StartAsync(
            order.Id,
            new StartWorkOrderRequest(null),
            CancellationToken.None);

        Assert.Equal(WorkOrderStatus.InProgress, started.Status);
        Assert.Equal(otherWorker.Id, started.AssignedWorkerId);
        Assert.Equal(new DateOnly(2026, 11, 12), started.StartedDate);
    }

    [Fact]
    public async Task UpdateOrder_EditsOnlyBeforeStartAndProtectsPlanEquipment()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var otherWorker = await AddWorkerAsync(db, "87654321");
        var installation = await AddInstallationAsync(db, client);
        var (equipment, _) = await AddEquipmentAsync(db, client, installation);
        var (otherEquipment, _) = await AddEquipmentAsync(
            db, client, installation, "EQP-00002");

        var manualOrder = await service.CreateAsync(
            OrderRequest(installation, worker),
            CancellationToken.None);

        var updated = await service.UpdateAsync(
            manualOrder.Id,
            new UpdateWorkOrderRequest(
                "  Cambio de compresor  ",
                "  Descripción nueva  ",
                RequestPriority.Urgent,
                equipment.Id,
                otherWorker.Id,
                "  Notas  "),
            CancellationToken.None);

        Assert.Equal("Cambio de compresor", updated.Title);
        Assert.Equal("Descripción nueva", updated.Description);
        Assert.Equal(RequestPriority.Urgent, updated.Priority);
        Assert.Equal(equipment.Id, updated.EquipmentId);
        Assert.Equal(otherWorker.Id, updated.AssignedWorkerId);
        Assert.Equal("Notas", updated.Notes);
        Assert.Contains("work_orders.updated", audit.Actions);

        var plan = await AddPlanAsync(
            db, client, installation, worker, equipment, code: "MNT-00001");

        var planOrder = await service.CreateAsync(
            PlanOrderRequest(plan),
            CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateAsync(
                planOrder.Id,
                new UpdateWorkOrderRequest(
                    "Título",
                    null,
                    RequestPriority.Normal,
                    otherEquipment.Id,
                    worker.Id,
                    null),
                CancellationToken.None));

        await service.StartAsync(
            manualOrder.Id,
            new StartWorkOrderRequest(null),
            CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateAsync(
                manualOrder.Id,
                new UpdateWorkOrderRequest(
                    "Título",
                    null,
                    RequestPriority.Normal,
                    null,
                    worker.Id,
                    null),
                CancellationToken.None));
    }

    [Fact]
    public async Task CancelOrder_RequiresReasonAndBlocksFurtherWork()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var order = await service.CreateAsync(
            OrderRequest(installation, worker),
            CancellationToken.None);

        var missingReason = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CancelAsync(
                order.Id,
                new CancelWorkOrderRequest("   "),
                CancellationToken.None));
        Assert.True(missingReason.Errors.ContainsKey("Reason"));

        var cancelled = await service.CancelAsync(
            order.Id,
            new CancelWorkOrderRequest("  El cliente canceló la visita  "),
            CancellationToken.None);

        Assert.Equal(WorkOrderStatus.Cancelled, cancelled.Status);
        Assert.Equal("El cliente canceló la visita", cancelled.CancellationReason);
        Assert.Contains("work_orders.cancelled", audit.Actions);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CancelAsync(
                order.Id,
                new CancelWorkOrderRequest("Otra vez"),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.StartAsync(
                order.Id,
                new StartWorkOrderRequest(null),
                CancellationToken.None));
    }

    [Fact]
    public async Task GetPaged_FiltersOverdueStatusTypeAndDateRange()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var overdue = await service.CreateAsync(
            OrderRequest(
                installation,
                worker,
                title: "  Reparación urgente  ",
                reportedDate: new DateOnly(2026, 10, 30),
                scheduledDate: new DateOnly(2026, 11, 1)),
            CancellationToken.None);

        var upcoming = await service.CreateAsync(
            OrderRequest(
                installation,
                worker,
                type: WorkOrderType.Preventive,
                priority: RequestPriority.Normal,
                title: "  Mantenimiento programado  ",
                scheduledDate: new DateOnly(2026, 11, 20)),
            CancellationToken.None);

        var open = await service.CreateAsync(
            OrderRequest(
                installation,
                worker,
                title: "  Revisión sin programar  "),
            CancellationToken.None);

        var cancelled = await service.CreateAsync(
            OrderRequest(
                installation,
                worker,
                title: "  Orden anulada  ",
                reportedDate: new DateOnly(2026, 10, 30),
                scheduledDate: new DateOnly(2026, 11, 1)),
            CancellationToken.None);

        await service.CancelAsync(
            cancelled.Id,
            new CancelWorkOrderRequest("Duplicada"),
            CancellationToken.None);

        var overdueResult = await service.GetPagedAsync(
            new WorkOrderQuery { Overdue = true },
            CancellationToken.None);

        var overdueItem = Assert.Single(overdueResult.Items);
        Assert.Equal(overdue.Id, overdueItem.Id);
        Assert.True(overdueItem.IsOverdue);

        var notOverdue = await service.GetPagedAsync(
            new WorkOrderQuery { Overdue = false },
            CancellationToken.None);
        Assert.Equal(3, notOverdue.TotalItems);
        Assert.Contains(notOverdue.Items, o => o.Id == upcoming.Id);
        Assert.Contains(notOverdue.Items, o => o.Id == open.Id);
        Assert.Contains(notOverdue.Items, o => o.Id == cancelled.Id);

        var scheduledOnly = await service.GetPagedAsync(
            new WorkOrderQuery { Status = WorkOrderStatus.Scheduled },
            CancellationToken.None);
        Assert.Equal(2, scheduledOnly.TotalItems);

        var preventiveOnly = await service.GetPagedAsync(
            new WorkOrderQuery { Type = WorkOrderType.Preventive },
            CancellationToken.None);
        Assert.Equal(upcoming.Id, Assert.Single(preventiveOnly.Items).Id);

        var bySearch = await service.GetPagedAsync(
            new WorkOrderQuery { Search = "urgente" },
            CancellationToken.None);
        Assert.Equal(overdue.Id, Assert.Single(bySearch.Items).Id);

        var byDateRange = await service.GetPagedAsync(
            new WorkOrderQuery
            {
                FromDate = new DateOnly(2026, 11, 15),
                ToDate = new DateOnly(2026, 11, 30),
            },
            CancellationToken.None);
        Assert.Equal(upcoming.Id, Assert.Single(byDateRange.Items).Id);

        var byStatusAndClient = await service.GetPagedAsync(
            new WorkOrderQuery
            {
                Status = WorkOrderStatus.Open,
                ClientId = client.Id,
                AssignedWorkerId = worker.Id,
            },
            CancellationToken.None);
        Assert.Equal(open.Id, Assert.Single(byStatusAndClient.Items).Id);

        await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.GetPagedAsync(
                new WorkOrderQuery
                {
                    FromDate = new DateOnly(2026, 11, 20),
                    ToDate = new DateOnly(2026, 11, 1),
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task GetById_ThrowsNotFoundForUnknownOrder()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public void WorkOrderValidation_RequiresTitleAndCompletionData()
    {
        var createValidator = new CreateWorkOrderRequestValidator();

        var invalidCreate = createValidator.Validate(new CreateWorkOrderRequest(
            null,
            null,
            null,
            WorkOrderType.Corrective,
            RequestPriority.Normal,
            null,
            "   ",
            null,
            null,
            null,
            null));

        Assert.False(invalidCreate.IsValid);
        Assert.Contains(invalidCreate.Errors, e => e.PropertyName == nameof(
            CreateWorkOrderRequest.InstallationId));
        Assert.Contains(invalidCreate.Errors, e => e.PropertyName == nameof(
            CreateWorkOrderRequest.AssignedWorkerId));
        Assert.Contains(invalidCreate.Errors, e => e.PropertyName == nameof(
            CreateWorkOrderRequest.Title));

        var completeValidator = new CompleteWorkOrderRequestValidator();

        var invalidComplete = completeValidator.Validate(
            new CompleteWorkOrderRequest(null, "  ", null, "  ", null));

        Assert.False(invalidComplete.IsValid);
        Assert.Contains(invalidComplete.Errors, e => e.PropertyName == nameof(
            CompleteWorkOrderRequest.Diagnosis));
        Assert.Contains(invalidComplete.Errors, e => e.PropertyName == nameof(
            CompleteWorkOrderRequest.Activities));

        var partValidator = new AddWorkOrderPartRequestValidator();

        var invalidPart = partValidator.Validate(
            new AddWorkOrderPartRequest(Guid.Empty, 0m, null));

        Assert.False(invalidPart.IsValid);
        Assert.Contains(invalidPart.Errors, e => e.PropertyName == nameof(
            AddWorkOrderPartRequest.InventoryItemId));
        Assert.Contains(invalidPart.Errors, e => e.PropertyName == nameof(
            AddWorkOrderPartRequest.Quantity));
    }
}
