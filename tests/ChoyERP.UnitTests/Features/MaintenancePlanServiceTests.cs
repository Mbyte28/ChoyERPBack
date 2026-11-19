using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Features.Maintenance;
using ChoyERP.Application.Features.Maintenance.Dtos;
using ChoyERP.Application.Features.Maintenance.Validators;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Equipment;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Inventory;
using ChoyERP.Domain.Entities.Maintenance;
using ChoyERP.Domain.Entities.Workers;
using ChoyERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.UnitTests.Features;

public sealed class MaintenancePlanServiceTests
{
    private static MaintenancePlanService NewService(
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

    private static CreateMaintenancePlanRequest PlanRequest(
        Installation installation,
        Worker worker,
        string name = "  Cambio de aceite  ",
        MaintenanceFrequency frequency = MaintenanceFrequency.Monthly,
        int? intervalDays = null,
        DateOnly? startDate = null,
        DateOnly? nextDueDate = null,
        DateOnly? endDate = null,
        Guid? equipmentId = null,
        string? description = "  Revisión mensual del compresor  ",
        string? notes = "  Notas del plan  ") =>
        new(
            installation.Id,
            equipmentId,
            name,
            description,
            frequency,
            intervalDays,
            startDate ?? new DateOnly(2026, 11, 20),
            nextDueDate,
            endDate,
            worker.Id,
            notes);

    [Fact]
    public async Task CreatePlan_GeneratesCode_InheritsClientAndTrimsFields()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var (equipment, _) = await AddEquipmentAsync(db, client, installation);

        var plan = await service.CreateAsync(
            PlanRequest(installation, worker, equipmentId: equipment.Id),
            CancellationToken.None);

        Assert.Equal("MNT-00001", plan.Code);
        Assert.Equal(client.Id, plan.ClientId);
        Assert.Equal(client.Name, plan.ClientName);
        Assert.Equal(installation.Id, plan.InstallationId);
        Assert.Equal(installation.Code, plan.InstallationCode);
        Assert.Equal(equipment.Id, plan.EquipmentId);
        Assert.Equal(equipment.Code, plan.EquipmentCode);
        Assert.Equal("Cambio de aceite", plan.Name);
        Assert.Equal("Revisión mensual del compresor", plan.Description);
        Assert.Equal(MaintenanceFrequency.Monthly, plan.Frequency);
        Assert.Null(plan.IntervalDays);
        Assert.Equal(new DateOnly(2026, 11, 20), plan.StartDate);
        Assert.Equal(new DateOnly(2026, 11, 20), plan.NextDueDate);
        Assert.Null(plan.EndDate);
        Assert.True(plan.IsActive);
        Assert.False(plan.IsOverdue);
        Assert.Equal(worker.Id, plan.ResponsibleWorkerId);
        Assert.Equal("Luis Paredes", plan.ResponsibleWorkerName);
        Assert.Equal("Notas del plan", plan.Notes);
        Assert.Contains("maintenance.plans.created", audit.Actions);
    }

    [Fact]
    public async Task CreatePlan_StoresCustomIntervalAndUsesItAsDefaultDueDate()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var plan = await service.CreateAsync(
            PlanRequest(
                installation,
                worker,
                frequency: MaintenanceFrequency.Custom,
                intervalDays: 45,
                startDate: new DateOnly(2026, 11, 1)),
            CancellationToken.None);

        Assert.Equal(MaintenanceFrequency.Custom, plan.Frequency);
        Assert.Equal(45, plan.IntervalDays);
        Assert.Equal(new DateOnly(2026, 11, 1), plan.NextDueDate);
        Assert.True(plan.IsOverdue);
    }

    [Fact]
    public async Task CreatePlan_RejectsInvalidCustomIntervalAndDates()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var missingInterval = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                PlanRequest(
                    installation,
                    worker,
                    frequency: MaintenanceFrequency.Custom,
                    intervalDays: null),
                CancellationToken.None));
        Assert.True(missingInterval.Errors.ContainsKey("IntervalDays"));

        var zeroInterval = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                PlanRequest(
                    installation,
                    worker,
                    frequency: MaintenanceFrequency.Custom,
                    intervalDays: 0),
                CancellationToken.None));
        Assert.True(zeroInterval.Errors.ContainsKey("IntervalDays"));

        var nextDueBeforeStart = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                PlanRequest(
                    installation,
                    worker,
                    startDate: new DateOnly(2026, 11, 20),
                    nextDueDate: new DateOnly(2026, 11, 10)),
                CancellationToken.None));
        Assert.True(nextDueBeforeStart.Errors.ContainsKey("NextDueDate"));

        var endBeforeStart = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                PlanRequest(
                    installation,
                    worker,
                    startDate: new DateOnly(2026, 11, 20),
                    endDate: new DateOnly(2026, 11, 10)),
                CancellationToken.None));
        Assert.True(endBeforeStart.Errors.ContainsKey("EndDate"));

        var endBeforeNextDue = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CreateAsync(
                PlanRequest(
                    installation,
                    worker,
                    startDate: new DateOnly(2026, 11, 1),
                    nextDueDate: new DateOnly(2026, 12, 1),
                    endDate: new DateOnly(2026, 11, 15)),
                CancellationToken.None));
        Assert.True(endBeforeNextDue.Errors.ContainsKey("EndDate"));
    }

    [Fact]
    public async Task CreatePlan_RejectsEquipmentFromAnotherInstallationOrRetired()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client, "INS-00001");
        var otherInstallation = await AddInstallationAsync(db, client, "INS-00002");
        var (foreignEquipment, _) = await AddEquipmentAsync(
            db, client, otherInstallation, "EQP-00002");
        var (retiredEquipment, _) = await AddEquipmentAsync(
            db, client, installation, "EQP-00003", EquipmentStatus.Retired);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                PlanRequest(installation, worker, equipmentId: foreignEquipment.Id),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                PlanRequest(installation, worker, equipmentId: retiredEquipment.Id),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreatePlan_RejectsInactiveClientOrWorker()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var inactiveClient = await AddClientAsync(db, "CLI-00001", isActive: false);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, inactiveClient);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                PlanRequest(installation, worker),
                CancellationToken.None));

        var activeClient = await AddClientAsync(db, "CLI-00002");
        var activeInstallation = await AddInstallationAsync(db, activeClient, "INS-00002");
        var inactiveWorker = await AddWorkerAsync(db, "87654321", isActive: false);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                PlanRequest(activeInstallation, inactiveWorker),
                CancellationToken.None));
    }

    [Fact]
    public async Task UpdatePlan_ReplacesFieldsAndKeepsCurrentDueDateWhenOmitted()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var (equipment, _) = await AddEquipmentAsync(db, client, installation);

        var plan = await service.CreateAsync(
            PlanRequest(
                installation,
                worker,
                frequency: MaintenanceFrequency.Custom,
                intervalDays: 45,
                startDate: new DateOnly(2026, 11, 1),
                nextDueDate: new DateOnly(2026, 11, 15),
                endDate: new DateOnly(2027, 12, 31)),
            CancellationToken.None);

        var updated = await service.UpdateAsync(
            plan.Id,
            new UpdateMaintenancePlanRequest(
                equipment.Id,
                "  Plan trimestral  ",
                "   ",
                MaintenanceFrequency.Quarterly,
                null,
                new DateOnly(2026, 11, 1),
                null,
                new DateOnly(2027, 12, 31),
                worker.Id,
                null),
            CancellationToken.None);

        Assert.Equal("Plan trimestral", updated.Name);
        Assert.Null(updated.Description);
        Assert.Null(updated.Notes);
        Assert.Equal(equipment.Id, updated.EquipmentId);
        Assert.Equal(MaintenanceFrequency.Quarterly, updated.Frequency);
        Assert.Null(updated.IntervalDays);
        Assert.Equal(new DateOnly(2026, 11, 15), updated.NextDueDate);
        Assert.Contains("maintenance.plans.updated", audit.Actions);

        var invalid = await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.UpdateAsync(
                plan.Id,
                new UpdateMaintenancePlanRequest(
                    null,
                    "Plan",
                    null,
                    MaintenanceFrequency.Custom,
                    0,
                    new DateOnly(2026, 11, 1),
                    null,
                    null,
                    worker.Id,
                    null),
                CancellationToken.None));
        Assert.True(invalid.Errors.ContainsKey("IntervalDays"));

        var otherInstallation = await AddInstallationAsync(db, client, "INS-00002");
        var (foreignEquipment, _) = await AddEquipmentAsync(
            db, client, otherInstallation, "EQP-00002");

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateAsync(
                plan.Id,
                new UpdateMaintenancePlanRequest(
                    foreignEquipment.Id,
                    "Plan",
                    null,
                    MaintenanceFrequency.Monthly,
                    null,
                    new DateOnly(2026, 11, 1),
                    null,
                    null,
                    worker.Id,
                    null),
                CancellationToken.None));
    }

    [Fact]
    public async Task SetStatus_DeactivatesAndBlocksReactivationWhenExpired()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var current = await service.CreateAsync(
            PlanRequest(
                installation,
                worker,
                startDate: new DateOnly(2026, 11, 1),
                endDate: new DateOnly(2026, 12, 31)),
            CancellationToken.None);

        var deactivated = await service.SetStatusAsync(
            current.Id, false, CancellationToken.None);
        Assert.False(deactivated.IsActive);
        Assert.Contains("maintenance.plans.deactivated", audit.Actions);

        var reactivated = await service.SetStatusAsync(
            current.Id, true, CancellationToken.None);
        Assert.True(reactivated.IsActive);
        Assert.Contains("maintenance.plans.activated", audit.Actions);

        var expired = await service.CreateAsync(
            PlanRequest(
                installation,
                worker,
                name: "Plan vencido",
                startDate: new DateOnly(2026, 9, 1),
                nextDueDate: new DateOnly(2026, 10, 1),
                endDate: new DateOnly(2026, 10, 31)),
            CancellationToken.None);

        await service.SetStatusAsync(expired.Id, false, CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.SetStatusAsync(expired.Id, true, CancellationToken.None));
    }

    [Fact]
    public async Task GetPaged_FiltersOverdueFrequencyAndSearch()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var (equipment, _) = await AddEquipmentAsync(db, client, installation);

        var overdue = await service.CreateAsync(
            PlanRequest(
                installation,
                worker,
                name: "  Lubricación  ",
                startDate: new DateOnly(2026, 10, 1),
                nextDueDate: new DateOnly(2026, 10, 1)),
            CancellationToken.None);

        var upcoming = await service.CreateAsync(
            PlanRequest(
                installation,
                worker,
                name: "  Ajuste de válvulas  ",
                equipmentId: equipment.Id,
                startDate: new DateOnly(2026, 11, 20)),
            CancellationToken.None);

        var inactiveOverdue = await service.CreateAsync(
            PlanRequest(
                installation,
                worker,
                name: "  Limpieza  ",
                startDate: new DateOnly(2026, 10, 1),
                nextDueDate: new DateOnly(2026, 10, 1)),
            CancellationToken.None);

        await service.SetStatusAsync(inactiveOverdue.Id, false, CancellationToken.None);

        var overdueResult = await service.GetPagedAsync(
            new MaintenancePlanQuery { Overdue = true },
            CancellationToken.None);
        var overdueItem = Assert.Single(overdueResult.Items);
        Assert.Equal(overdue.Id, overdueItem.Id);
        Assert.True(overdueItem.IsOverdue);

        var notOverdueResult = await service.GetPagedAsync(
            new MaintenancePlanQuery { Overdue = false },
            CancellationToken.None);
        Assert.Equal(2, notOverdueResult.TotalItems);
        Assert.Contains(notOverdueResult.Items, p => p.Id == upcoming.Id);
        Assert.Contains(notOverdueResult.Items, p => p.Id == inactiveOverdue.Id);
        Assert.All(
            notOverdueResult.Items.Where(p => p.Id == upcoming.Id),
            p => Assert.False(p.IsOverdue));

        var bySearch = await service.GetPagedAsync(
            new MaintenancePlanQuery { Search = "válvulas" },
            CancellationToken.None);
        var searchItem = Assert.Single(bySearch.Items);
        Assert.Equal(upcoming.Id, searchItem.Id);

        var byEquipment = await service.GetPagedAsync(
            new MaintenancePlanQuery { EquipmentId = equipment.Id },
            CancellationToken.None);
        Assert.Equal(upcoming.Id, Assert.Single(byEquipment.Items).Id);

        var byFrequency = await service.GetPagedAsync(
            new MaintenancePlanQuery { Frequency = MaintenanceFrequency.Monthly },
            CancellationToken.None);
        Assert.Equal(3, byFrequency.TotalItems);

        var byDueRange = await service.GetPagedAsync(
            new MaintenancePlanQuery
            {
                DueFrom = new DateOnly(2026, 10, 1),
                DueTo = new DateOnly(2026, 10, 1),
            },
            CancellationToken.None);
        Assert.Equal(2, byDueRange.TotalItems);

        await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.GetPagedAsync(
                new MaintenancePlanQuery
                {
                    DueFrom = new DateOnly(2026, 11, 20),
                    DueTo = new DateOnly(2026, 11, 1),
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task GetById_ThrowsNotFoundForUnknownPlan()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public void PlanValidation_RequiresNameAndCustomInterval()
    {
        var validator = new CreateMaintenancePlanRequestValidator();

        var result = validator.Validate(new CreateMaintenancePlanRequest(
            Guid.Empty,
            null,
            "   ",
            null,
            MaintenanceFrequency.Custom,
            null,
            new DateOnly(2026, 11, 20),
            null,
            null,
            Guid.Empty,
            null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(
            CreateMaintenancePlanRequest.InstallationId));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(
            CreateMaintenancePlanRequest.ResponsibleWorkerId));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(
            CreateMaintenancePlanRequest.Name));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(
            CreateMaintenancePlanRequest.IntervalDays));
    }
}
