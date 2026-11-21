using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Features.Engineering;
using ChoyERP.Application.Features.Engineering.Dtos;
using ChoyERP.Application.Features.Engineering.Validators;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Engineering;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Inventory;
using ChoyERP.Domain.Entities.Workers;
using ChoyERP.Infrastructure.Persistence;

namespace ChoyERP.UnitTests.Features;

public sealed class EngineeringServiceTests
{
    private static RefrigerationSystemService NewService(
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

    private static async Task<Project> AddProjectAsync(
        AppDbContext db,
        Client client,
        string code = "PRY-00001",
        ProjectStatus status = ProjectStatus.InProgress)
    {
        var project = new Project
        {
            Code = code,
            ContractId = Guid.NewGuid(),
            ClientId = client.Id,
            Client = client,
            Name = $"Proyecto {code}",
            Status = status,
        };

        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project;
    }

    private static async Task<Installation> AddInstallationAsync(
        AppDbContext db,
        Client client,
        Project project,
        string code = "INS-00001")
    {
        var installation = new Installation
        {
            Code = code,
            ClientId = client.Id,
            Client = client,
            ProjectId = project.Id,
            Project = project,
            Name = $"Instalación {code}",
            Status = InstallationStatus.Scheduled,
        };

        db.Installations.Add(installation);
        await db.SaveChangesAsync();
        return installation;
    }

    private static async Task<InventoryItem> AddInventoryItemAsync(
        AppDbContext db,
        string code = "ART-00001")
    {
        var item = new InventoryItem
        {
            Code = code,
            Name = "Compresor semihermético",
            Category = InventoryCategory.Equipment,
            Unit = InventoryUnit.Unit,
            QuantityOnHand = 5m,
            AverageUnitCost = 1200m,
            MinimumStock = 1m,
            IsActive = true,
        };

        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    private static CreateRefrigerationSystemRequest NewSystemRequest(
        Guid projectId,
        Guid? installationId = null,
        Guid? workerId = null,
        string name = "Cámara frigorífica principal") =>
        new(
            projectId,
            installationId,
            name,
            "Diseño inicial del sistema",
            RefrigerationSystemType.ColdRoom,
            "Planta norte",
            -18m,
            -20m,
            -15m,
            45.5m,
            "R-404A",
            "Aislamiento de poliuretano de 100 mm",
            workerId,
            new DateOnly(2026, 11, 10),
            "Revisar con el cliente.");

    private static CreateSystemComponentRequest NewComponentRequest(
        Guid? inventoryItemId = null,
        string name = "Compresor principal") =>
        new(
            inventoryItemId,
            name,
            SystemComponentType.Compressor,
            "Bitzer",
            "4FC-3.2",
            "SN-001",
            2m,
            "unidad",
            "10 kW",
            "Compresor semihermético",
            null);

    [Fact]
    public async Task CreateSystem_GeneratesCode_AndLinksProjectClientAndInstallation()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var systems = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var project = await AddProjectAsync(db, client);
        var installation = await AddInstallationAsync(db, client, project);

        var system = await systems.CreateAsync(
            NewSystemRequest(project.Id, installation.Id, worker.Id),
            CancellationToken.None);

        Assert.Equal("SYS-00001", system.Code);
        Assert.Equal(project.Id, system.ProjectId);
        Assert.Equal(project.Code, system.ProjectCode);
        Assert.Equal(client.Id, system.ClientId);
        Assert.Equal(client.Name, system.ClientName);
        Assert.Equal(installation.Id, system.InstallationId);
        Assert.Equal(installation.Code, system.InstallationCode);
        Assert.Equal(RefrigerationSystemStatus.Draft, system.Status);
        Assert.Equal(RefrigerationSystemType.ColdRoom, system.Type);
        Assert.Equal(45.5m, system.CapacityKw);
        Assert.Equal(worker.Id, system.ResponsibleWorkerId);
        Assert.Equal("Luis Paredes", system.ResponsibleWorkerName);
        Assert.Empty(system.Components);
        Assert.Equal(0, system.DocumentCount);
        Assert.Contains("engineering.systems.created", audit.Actions);
    }

    [Fact]
    public async Task CreateSystem_RejectsCancelledProject_InactiveClient_AndForeignInstallation()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var systems = NewService(db, audit, clock);

        var cancelledClient = await AddClientAsync(db, "CLI-00001");
        var cancelledProject = await AddProjectAsync(
            db, cancelledClient, "PRY-00001", ProjectStatus.Cancelled);

        await Assert.ThrowsAsync<ConflictException>(() =>
            systems.CreateAsync(
                NewSystemRequest(cancelledProject.Id),
                CancellationToken.None));

        var inactiveClient = await AddClientAsync(db, "CLI-00002", isActive: false);
        var inactiveProject = await AddProjectAsync(db, inactiveClient, "PRY-00002");

        await Assert.ThrowsAsync<ConflictException>(() =>
            systems.CreateAsync(
                NewSystemRequest(inactiveProject.Id),
                CancellationToken.None));

        var client = await AddClientAsync(db, "CLI-00003");
        var project = await AddProjectAsync(db, client, "PRY-00003");
        var otherProject = await AddProjectAsync(db, client, "PRY-00004");
        var foreignInstallation = await AddInstallationAsync(db, client, otherProject);

        await Assert.ThrowsAsync<ConflictException>(() =>
            systems.CreateAsync(
                NewSystemRequest(project.Id, foreignInstallation.Id),
                CancellationToken.None));

        var inactiveWorker = await AddWorkerAsync(db, "87654321", isActive: false);

        await Assert.ThrowsAsync<ConflictException>(() =>
            systems.CreateAsync(
                NewSystemRequest(project.Id, workerId: inactiveWorker.Id),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateSystem_RejectsInvalidTemperatureRange()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var systems = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var project = await AddProjectAsync(db, client);

        var request = NewSystemRequest(project.Id) with
        {
            OperatingTemperatureMinC = 10m,
            OperatingTemperatureMaxC = 5m,
        };

        var error = await Assert.ThrowsAsync<ValidationAppException>(() =>
            systems.CreateAsync(request, CancellationToken.None));

        Assert.Contains("OperatingTemperatureMaxC", error.Errors.Keys);
    }

    [Fact]
    public async Task SystemStatus_ApprovalRequiresComponent_InstallationRequiresInstallation_AndFinalIsImmutable()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var systems = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var project = await AddProjectAsync(db, client);
        var installation = await AddInstallationAsync(db, client, project);
        var system = await systems.CreateAsync(
            NewSystemRequest(project.Id), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            systems.SetStatusAsync(
                system.Id,
                new SetRefrigerationSystemStatusRequest(
                    RefrigerationSystemStatus.Approved, null, null),
                CancellationToken.None));

        await systems.AddComponentAsync(
            system.Id, NewComponentRequest(), CancellationToken.None);

        var approved = await systems.SetStatusAsync(
            system.Id,
            new SetRefrigerationSystemStatusRequest(
                RefrigerationSystemStatus.Approved, null, "Diseño aprobado"),
            CancellationToken.None);

        Assert.Equal(RefrigerationSystemStatus.Approved, approved.Status);
        Assert.Equal(new DateOnly(2026, 11, 12), approved.ApprovedDate);

        await Assert.ThrowsAsync<ConflictException>(() =>
            systems.AddComponentAsync(
                system.Id,
                NewComponentRequest(name: "Evaporador"),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            systems.SetStatusAsync(
                system.Id,
                new SetRefrigerationSystemStatusRequest(
                    RefrigerationSystemStatus.Installed, null, null),
                CancellationToken.None));

        var installed = await systems.SetStatusAsync(
            system.Id,
            new SetRefrigerationSystemStatusRequest(
                RefrigerationSystemStatus.Installed, installation.Id, "Montado en planta"),
            CancellationToken.None);

        Assert.Equal(RefrigerationSystemStatus.Installed, installed.Status);
        Assert.Equal(installation.Id, installed.InstallationId);
        Assert.Equal(new DateOnly(2026, 11, 12), installed.InstalledDate);

        await Assert.ThrowsAsync<ConflictException>(() =>
            systems.UpdateAsync(
                system.Id,
                new UpdateRefrigerationSystemRequest(
                    installation.Id,
                    "Nombre nuevo",
                    null,
                    RefrigerationSystemType.ColdRoom,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    new DateOnly(2026, 11, 10),
                    null),
                CancellationToken.None));

        var retired = await systems.SetStatusAsync(
            system.Id,
            new SetRefrigerationSystemStatusRequest(
                RefrigerationSystemStatus.Retired, null, "Fuera de servicio"),
            CancellationToken.None);

        Assert.Equal(RefrigerationSystemStatus.Retired, retired.Status);
        Assert.Contains("engineering.systems.status_changed", audit.Actions);
    }

    [Fact]
    public async Task Components_CanBeAddedUpdatedAndRemovedWhileDraft()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var systems = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var project = await AddProjectAsync(db, client);
        var item = await AddInventoryItemAsync(db);
        var system = await systems.CreateAsync(
            NewSystemRequest(project.Id), CancellationToken.None);

        var withComponent = await systems.AddComponentAsync(
            system.Id,
            NewComponentRequest(item.Id),
            CancellationToken.None);

        var component = Assert.Single(withComponent.Components);
        Assert.Equal(item.Id, component.InventoryItemId);
        Assert.Equal(item.Code, component.InventoryItemCode);
        Assert.Equal(2m, component.Quantity);

        var updated = await systems.UpdateComponentAsync(
            system.Id,
            component.Id,
            new UpdateSystemComponentRequest(
                null,
                "Compresor de reserva",
                SystemComponentType.Compressor,
                "Copeland",
                "ZR-94",
                null,
                1m,
                "unidad",
                "8 kW",
                null,
                null),
            CancellationToken.None);

        var updatedComponent = Assert.Single(updated.Components);
        Assert.Equal("Compresor de reserva", updatedComponent.Name);
        Assert.Equal("Copeland", updatedComponent.Brand);
        Assert.Null(updatedComponent.InventoryItemId);

        var removed = await systems.RemoveComponentAsync(
            system.Id, component.Id, CancellationToken.None);

        Assert.Empty(removed.Components);
        Assert.Contains("engineering.systems.component_removed", audit.Actions);
    }

    [Fact]
    public async Task SystemQuery_FiltersAndSearchesByNameTypeAndStatus()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var systems = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var project = await AddProjectAsync(db, client);

        var coldRoom = await systems.CreateAsync(
            NewSystemRequest(project.Id, name: "Cámara de producto terminado"),
            CancellationToken.None);

        await systems.CreateAsync(
            NewSystemRequest(project.Id, name: "Túnel de congelamiento") with
            {
                Type = RefrigerationSystemType.FreezingTunnel,
            },
            CancellationToken.None);

        var search = await systems.GetPagedAsync(
            new RefrigerationSystemQuery { Search = "túnel" },
            CancellationToken.None);

        Assert.Equal("SYS-00002", Assert.Single(search.Items).Code);

        var byType = await systems.GetPagedAsync(
            new RefrigerationSystemQuery { Type = RefrigerationSystemType.ColdRoom },
            CancellationToken.None);

        Assert.Equal(coldRoom.Id, Assert.Single(byType.Items).Id);

        var byStatus = await systems.GetPagedAsync(
            new RefrigerationSystemQuery { Status = RefrigerationSystemStatus.Draft },
            CancellationToken.None);

        Assert.Equal(2, byStatus.TotalItems);
    }

    [Fact]
    public void Validators_RejectInvalidSystemAndComponentRequests()
    {
        var createValidator = new CreateRefrigerationSystemRequestValidator();

        var invalidCreate = createValidator.Validate(
            new CreateRefrigerationSystemRequest(
                Guid.Empty,
                null,
                " ",
                new string('x', 2001),
                (RefrigerationSystemType)99,
                new string('x', 301),
                -10m,
                5m,
                0m,
                0m,
                new string('x', 101),
                new string('x', 4001),
                null,
                new DateOnly(2026, 11, 10),
                new string('x', 2001)));

        Assert.False(invalidCreate.IsValid);
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "ProjectId");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "Name");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "Type");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "Location");
        Assert.Contains(
            invalidCreate.Errors,
            error => error.PropertyName == "OperatingTemperatureMaxC");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "CapacityKw");

        var validCreate = createValidator.Validate(NewSystemRequest(Guid.NewGuid()));
        Assert.True(validCreate.IsValid);

        var componentValidator = new CreateSystemComponentRequestValidator();

        var invalidComponent = componentValidator.Validate(
            new CreateSystemComponentRequest(
                null,
                " ",
                (SystemComponentType)99,
                new string('x', 101),
                new string('x', 101),
                new string('x', 101),
                0m,
                new string('x', 31),
                new string('x', 101),
                new string('x', 2001),
                new string('x', 1001)));

        Assert.False(invalidComponent.IsValid);
        Assert.Contains(invalidComponent.Errors, error => error.PropertyName == "Name");
        Assert.Contains(invalidComponent.Errors, error => error.PropertyName == "Type");
        Assert.Contains(invalidComponent.Errors, error => error.PropertyName == "Quantity");
        Assert.Contains(invalidComponent.Errors, error => error.PropertyName == "Brand");
        Assert.Contains(invalidComponent.Errors, error => error.PropertyName == "Unit");
    }
}
