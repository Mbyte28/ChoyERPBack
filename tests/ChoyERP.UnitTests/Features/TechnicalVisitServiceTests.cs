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

public sealed class TechnicalVisitServiceTests
{
    private static TechnicalVisitService NewService(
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

    private static async Task<InstalledEquipment> AddEquipmentAsync(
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
            QuantityOnHand = 0m,
            AverageUnitCost = 0m,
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
        return equipment;
    }

    private static CreateTechnicalVisitRequest CreateRequest(
        Installation installation,
        Worker worker,
        VisitPurpose purpose = VisitPurpose.Inspection,
        DateOnly? scheduledDate = null,
        string reason = "  Revisión general  ") =>
        new(
            installation.Id,
            purpose,
            scheduledDate ?? new DateOnly(2026, 11, 12),
            worker.Id,
            reason,
            "Notas de la visita");

    private static RecordInspectionRequest InspectionRequest(
        InstalledEquipment equipment,
        InspectionResult result = InspectionResult.PassWithObservations,
        IReadOnlyList<InspectionMeasurementRequest>? measurements = null) =>
        new(
            equipment.Id,
            result,
            "  Se detectó vibración leve  ",
            measurements);

    [Fact]
    public async Task CreateVisit_InheritsClientAndStartsScheduled()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var visit = await service.CreateAsync(
            CreateRequest(
                installation,
                worker,
                VisitPurpose.Corrective,
                new DateOnly(2026, 11, 15)),
            CancellationToken.None);

        Assert.Equal("VIS-00001", visit.Code);
        Assert.Equal(client.Id, visit.ClientId);
        Assert.Equal(client.Name, visit.ClientName);
        Assert.Equal(installation.Id, visit.InstallationId);
        Assert.Equal(installation.Code, visit.InstallationCode);
        Assert.Equal(VisitPurpose.Corrective, visit.Purpose);
        Assert.Equal(VisitStatus.Scheduled, visit.Status);
        Assert.Equal(new DateOnly(2026, 11, 15), visit.ScheduledDate);
        Assert.Null(visit.VisitDate);
        Assert.Equal(worker.Id, visit.ResponsibleWorkerId);
        Assert.Equal("Luis Paredes", visit.ResponsibleWorkerName);
        Assert.Equal("Revisión general", visit.Reason);
        Assert.Empty(visit.Inspections);
        Assert.Contains("visits.created", audit.Actions);
    }

    [Fact]
    public async Task CreateVisit_RejectsInactiveClientOrWorker()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var inactiveClient = await AddClientAsync(db, code: "CLI-00001", isActive: false);
        var worker = await AddWorkerAsync(db);
        var inactiveClientInstallation = await AddInstallationAsync(
            db, inactiveClient, "INS-00001");

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                CreateRequest(inactiveClientInstallation, worker),
                CancellationToken.None));

        var activeClient = await AddClientAsync(db, code: "CLI-00002");
        var installation = await AddInstallationAsync(db, activeClient, "INS-00002");
        var inactiveWorker = await AddWorkerAsync(db, "87654321", isActive: false);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(
                CreateRequest(installation, inactiveWorker),
                CancellationToken.None));
    }

    [Fact]
    public async Task RecordInspection_StoresMeasurementsAndRejectsDuplicate()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);
        var equipment = await AddEquipmentAsync(db, client, installation);

        var visit = await service.CreateAsync(
            CreateRequest(installation, worker),
            CancellationToken.None);

        var measurements = new[]
        {
            new InspectionMeasurementRequest("Temperatura", 4.5m, "°C", null),
            new InspectionMeasurementRequest("Presión", 12.75m, "bar", "Lectura estable"),
        };

        var inspected = await service.RecordInspectionAsync(
            visit.Id,
            InspectionRequest(equipment, InspectionResult.Fail, measurements),
            CancellationToken.None);

        var inspection = Assert.Single(inspected.Inspections);
        Assert.Equal(equipment.Id, inspection.EquipmentId);
        Assert.Equal(equipment.Code, inspection.EquipmentCode);
        Assert.Equal(equipment.SerialNumber, inspection.SerialNumber);
        Assert.Equal(InspectionResult.Fail, inspection.Result);
        Assert.Equal("Se detectó vibración leve", inspection.Observations);
        Assert.Equal(2, inspection.Measurements.Count);
        Assert.Contains(inspection.Measurements, m => m.Name == "Temperatura" && m.Value == 4.5m);
        Assert.Contains(
            inspection.Measurements,
            m => m.Name == "Presión" && m.Unit == "bar" && m.Notes == "Lectura estable");
        Assert.Contains("visits.inspection_recorded", audit.Actions);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.RecordInspectionAsync(
                visit.Id,
                InspectionRequest(equipment),
                CancellationToken.None));
    }

    [Fact]
    public async Task RecordInspection_RejectsEquipmentFromAnotherInstallationOrRetired()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client, "INS-00001");
        var otherInstallation = await AddInstallationAsync(db, client, "INS-00002");
        var foreignEquipment = await AddEquipmentAsync(
            db, client, otherInstallation, "EQP-00002");
        var retiredEquipment = await AddEquipmentAsync(
            db, client, installation, "EQP-00003", EquipmentStatus.Retired);

        var visit = await service.CreateAsync(
            CreateRequest(installation, worker),
            CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.RecordInspectionAsync(
                visit.Id,
                InspectionRequest(foreignEquipment),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.RecordInspectionAsync(
                visit.Id,
                InspectionRequest(retiredEquipment),
                CancellationToken.None));
    }

    [Fact]
    public async Task CompleteVisit_UsesTodayAndBlocksEditing()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var visit = await service.CreateAsync(
            CreateRequest(installation, worker),
            CancellationToken.None);

        await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CompleteAsync(
                visit.Id,
                new CompleteTechnicalVisitRequest(
                    new DateOnly(2026, 11, 13),
                    "Equipo operativo"),
                CancellationToken.None));

        var completed = await service.CompleteAsync(
            visit.Id,
            new CompleteTechnicalVisitRequest(null, "  Equipo operativo  "),
            CancellationToken.None);

        Assert.Equal(VisitStatus.Completed, completed.Status);
        Assert.Equal(new DateOnly(2026, 11, 12), completed.VisitDate);
        Assert.Equal("Equipo operativo", completed.Result);
        Assert.Equal(visit.ScheduledDate, completed.ScheduledDate);
        Assert.Contains("visits.completed", audit.Actions);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateAsync(
                visit.Id,
                new UpdateTechnicalVisitRequest(
                    VisitPurpose.Inspection,
                    null,
                    worker.Id,
                    "Cambio",
                    null),
                CancellationToken.None));
    }

    [Fact]
    public async Task CancelVisit_RequiresReasonAndBlocksCompletion()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var visit = await service.CreateAsync(
            CreateRequest(installation, worker),
            CancellationToken.None);

        await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.CancelAsync(
                visit.Id,
                new CancelTechnicalVisitRequest("   "),
                CancellationToken.None));

        var cancelled = await service.CancelAsync(
            visit.Id,
            new CancelTechnicalVisitRequest("  El cliente reprogramó  "),
            CancellationToken.None);

        Assert.Equal(VisitStatus.Cancelled, cancelled.Status);
        Assert.Equal("El cliente reprogramó", cancelled.CancellationReason);
        Assert.Contains("visits.cancelled", audit.Actions);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CompleteAsync(
                visit.Id,
                new CompleteTechnicalVisitRequest(null, "Resultado"),
                CancellationToken.None));
    }

    [Fact]
    public async Task GetPaged_FiltersByStatusPurposeAndDateRange()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var service = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var installation = await AddInstallationAsync(db, client);

        var first = await service.CreateAsync(
            CreateRequest(
                installation,
                worker,
                VisitPurpose.Inspection,
                new DateOnly(2026, 11, 10)),
            CancellationToken.None);

        await service.CreateAsync(
            CreateRequest(
                installation,
                worker,
                VisitPurpose.Preventive,
                new DateOnly(2026, 11, 12)),
            CancellationToken.None);

        await service.CreateAsync(
            CreateRequest(
                installation,
                worker,
                VisitPurpose.Inspection,
                new DateOnly(2026, 11, 20)),
            CancellationToken.None);

        await service.CompleteAsync(
            first.Id,
            new CompleteTechnicalVisitRequest(null, "Sin novedades"),
            CancellationToken.None);

        var scheduledInspections = await service.GetPagedAsync(
            new TechnicalVisitQuery
            {
                Status = VisitStatus.Scheduled,
                Purpose = VisitPurpose.Inspection,
                FromDate = new DateOnly(2026, 11, 11),
                ToDate = new DateOnly(2026, 11, 21),
            },
            CancellationToken.None);

        var result = Assert.Single(scheduledInspections.Items);
        Assert.Equal(new DateOnly(2026, 11, 20), result.ScheduledDate);

        var byClient = await service.GetPagedAsync(
            new TechnicalVisitQuery { Search = client.Name },
            CancellationToken.None);

        Assert.Equal(3, byClient.TotalItems);

        await Assert.ThrowsAsync<ValidationAppException>(() =>
            service.GetPagedAsync(
                new TechnicalVisitQuery
                {
                    FromDate = new DateOnly(2026, 11, 20),
                    ToDate = new DateOnly(2026, 11, 10),
                },
                CancellationToken.None));
    }

    [Fact]
    public void CreateVisitValidation_RequiresReasonAndInstallation()
    {
        var validator = new CreateTechnicalVisitRequestValidator();

        var result = validator.Validate(new CreateTechnicalVisitRequest(
            Guid.Empty,
            VisitPurpose.Inspection,
            null,
            Guid.Empty,
            "   ",
            null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(
            CreateTechnicalVisitRequest.InstallationId));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(
            CreateTechnicalVisitRequest.ResponsibleWorkerId));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(
            CreateTechnicalVisitRequest.Reason));
    }

    [Fact]
    public void InspectionValidation_RequiresMeasurementName()
    {
        var validator = new RecordInspectionRequestValidator();

        var result = validator.Validate(new RecordInspectionRequest(
            Guid.NewGuid(),
            InspectionResult.Pass,
            null,
            [new InspectionMeasurementRequest("  ", 1m, null, null)]));

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.PropertyName.EndsWith("Name", StringComparison.Ordinal));
    }
}
