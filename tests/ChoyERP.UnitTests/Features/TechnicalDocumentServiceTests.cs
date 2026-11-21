using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Features.Engineering;
using ChoyERP.Application.Features.Engineering.Dtos;
using ChoyERP.Application.Features.Engineering.Validators;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Engineering;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Workers;
using ChoyERP.Infrastructure.Persistence;

namespace ChoyERP.UnitTests.Features;

public sealed class TechnicalDocumentServiceTests
{
    private static TechnicalDocumentService NewService(
        AppDbContext db,
        FakeAuditService audit,
        FixedDateTimeProvider clock) =>
        new(db, audit, clock);

    private static async Task<Client> AddClientAsync(
        AppDbContext db,
        string code = "CLI-00001")
    {
        var client = new Client
        {
            Code = code,
            Name = $"Cliente {code}",
        };

        db.Clients.Add(client);
        await db.SaveChangesAsync();
        return client;
    }

    private static async Task<Worker> AddWorkerAsync(
        AppDbContext db,
        string document = "12345678")
    {
        var worker = new Worker
        {
            FirstName = "Luis",
            LastName = "Paredes",
            DocumentNumber = document,
        };

        db.Workers.Add(worker);
        await db.SaveChangesAsync();
        return worker;
    }

    private static async Task<Project> AddProjectAsync(
        AppDbContext db,
        Client client,
        string code = "PRY-00001")
    {
        var project = new Project
        {
            Code = code,
            ContractId = Guid.NewGuid(),
            ClientId = client.Id,
            Client = client,
            Name = $"Proyecto {code}",
            Status = ProjectStatus.InProgress,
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

    private static async Task<RefrigerationSystem> AddSystemAsync(
        AppDbContext db,
        Project project,
        Installation? installation = null,
        string code = "SYS-00001")
    {
        var system = new RefrigerationSystem
        {
            Code = code,
            ProjectId = project.Id,
            Project = project,
            ClientId = project.ClientId,
            InstallationId = installation?.Id,
            Installation = installation,
            Name = "Cámara frigorífica principal",
            Type = RefrigerationSystemType.ColdRoom,
            Status = RefrigerationSystemStatus.Draft,
            DesignDate = new DateOnly(2026, 11, 10),
        };

        db.RefrigerationSystems.Add(system);
        await db.SaveChangesAsync();
        return system;
    }

    private static CreateTechnicalDocumentRequest NewDocumentRequest(
        Guid? projectId = null,
        Guid? installationId = null,
        Guid? systemId = null,
        Guid? workerId = null,
        string title = "Plano de planta",
        TechnicalDocumentType type = TechnicalDocumentType.Blueprint) =>
        new(
            title,
            "Documento técnico del proyecto",
            type,
            projectId,
            installationId,
            systemId,
            "plano-planta.pdf",
            "https://files.choy.local/planos/plano-planta.pdf",
            "application/pdf",
            204800L,
            1,
            workerId,
            new DateOnly(2026, 11, 10),
            null);

    [Fact]
    public async Task CreateDocument_DerivesProjectAndInstallationFromSystem()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var documents = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var project = await AddProjectAsync(db, client);
        var installation = await AddInstallationAsync(db, client, project);
        var system = await AddSystemAsync(db, project, installation);

        var document = await documents.CreateAsync(
            NewDocumentRequest(systemId: system.Id, workerId: worker.Id),
            CancellationToken.None);

        Assert.Equal("DOC-00001", document.Code);
        Assert.Equal(project.Id, document.ProjectId);
        Assert.Equal(project.Code, document.ProjectCode);
        Assert.Equal(installation.Id, document.InstallationId);
        Assert.Equal(installation.Code, document.InstallationCode);
        Assert.Equal(system.Id, document.SystemId);
        Assert.Equal(system.Code, document.SystemCode);
        Assert.Equal(TechnicalDocumentStatus.Draft, document.Status);
        Assert.Equal(worker.Id, document.IssuedByWorkerId);
        Assert.Equal("Luis Paredes", document.IssuedByWorkerName);
        Assert.True(document.IsCurrent);
        Assert.Contains("engineering.documents.created", audit.Actions);
    }

    [Fact]
    public async Task CreateDocument_WithoutTarget_IsValidationError()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var documents = NewService(db, audit, clock);

        var error = await Assert.ThrowsAsync<ValidationAppException>(() =>
            documents.CreateAsync(
                NewDocumentRequest(), CancellationToken.None));

        Assert.Contains("Target", error.Errors.Keys);

        var validator = new CreateTechnicalDocumentRequestValidator();
        var result = validator.Validate(NewDocumentRequest());

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, validationError => validationError.PropertyName == "Target");
    }

    [Fact]
    public async Task CreateDocument_RejectsTargetsThatDoNotMatch()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var documents = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var firstProject = await AddProjectAsync(db, client, "PRY-00001");
        var secondProject = await AddProjectAsync(db, client, "PRY-00002");
        var firstInstallation = await AddInstallationAsync(
            db, client, firstProject, "INS-00001");
        var secondInstallation = await AddInstallationAsync(
            db, client, secondProject, "INS-00002");
        var system = await AddSystemAsync(db, firstProject, firstInstallation);

        await Assert.ThrowsAsync<ConflictException>(() =>
            documents.CreateAsync(
                NewDocumentRequest(
                    projectId: firstProject.Id,
                    installationId: secondInstallation.Id),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            documents.CreateAsync(
                NewDocumentRequest(
                    projectId: secondProject.Id,
                    systemId: system.Id),
                CancellationToken.None));

        await Assert.ThrowsAsync<ConflictException>(() =>
            documents.CreateAsync(
                NewDocumentRequest(
                    installationId: secondInstallation.Id,
                    systemId: system.Id),
                CancellationToken.None));
    }

    [Fact]
    public async Task ApproveAndObsoleteDocument_EnforceStatusRules()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var documents = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var project = await AddProjectAsync(db, client);
        var system = await AddSystemAsync(db, project);

        var document = await documents.CreateAsync(
            NewDocumentRequest(systemId: system.Id),
            CancellationToken.None);

        var approved = await documents.SetStatusAsync(
            document.Id,
            new SetTechnicalDocumentStatusRequest(
                TechnicalDocumentStatus.Approved, worker.Id, "Aprobado por ingeniería"),
            CancellationToken.None);

        Assert.Equal(TechnicalDocumentStatus.Approved, approved.Status);
        Assert.Equal(worker.Id, approved.ApprovedByWorkerId);
        Assert.Equal("Luis Paredes", approved.ApprovedByWorkerName);
        Assert.Equal(new DateOnly(2026, 11, 12), approved.ApprovedDate);

        await Assert.ThrowsAsync<ConflictException>(() =>
            documents.UpdateAsync(
                document.Id,
                new UpdateTechnicalDocumentRequest(
                    "Plano corregido",
                    null,
                    TechnicalDocumentType.Blueprint,
                    null,
                    null,
                    system.Id,
                    "plano-planta.pdf",
                    "https://files.choy.local/planos/plano-planta.pdf",
                    "application/pdf",
                    204800L,
                    1,
                    null,
                    new DateOnly(2026, 11, 10),
                    null),
                CancellationToken.None));

        var obsolete = await documents.SetStatusAsync(
            document.Id,
            new SetTechnicalDocumentStatusRequest(
                TechnicalDocumentStatus.Obsolete, null, "Reemplazado por la versión 2"),
            CancellationToken.None);

        Assert.Equal(TechnicalDocumentStatus.Obsolete, obsolete.Status);
        Assert.False(obsolete.IsCurrent);

        await Assert.ThrowsAsync<ConflictException>(() =>
            documents.SetStatusAsync(
                document.Id,
                new SetTechnicalDocumentStatusRequest(
                    TechnicalDocumentStatus.Approved, worker.Id, null),
                CancellationToken.None));
    }

    [Fact]
    public async Task DocumentQuery_FiltersBySystemStatusAndSearch()
    {
        var db = TestDb.Create();
        var audit = new FakeAuditService();
        var clock = new FixedDateTimeProvider();
        var documents = NewService(db, audit, clock);

        var client = await AddClientAsync(db);
        var worker = await AddWorkerAsync(db);
        var project = await AddProjectAsync(db, client);
        var system = await AddSystemAsync(db, project);

        var blueprint = await documents.CreateAsync(
            NewDocumentRequest(systemId: system.Id, title: "Plano de planta"),
            CancellationToken.None);

        await documents.CreateAsync(
            NewDocumentRequest(
                projectId: project.Id,
                title: "Memoria de cálculo",
                type: TechnicalDocumentType.Calculation),
            CancellationToken.None);

        var approved = await documents.CreateAsync(
            NewDocumentRequest(
                systemId: system.Id,
                title: "Manual del compresor",
                type: TechnicalDocumentType.Manual),
            CancellationToken.None);

        await documents.SetStatusAsync(
            approved.Id,
            new SetTechnicalDocumentStatusRequest(
                TechnicalDocumentStatus.Approved, worker.Id, null),
            CancellationToken.None);

        var bySystem = await documents.GetPagedAsync(
            new TechnicalDocumentQuery { SystemId = system.Id },
            CancellationToken.None);

        Assert.Equal(2, bySystem.TotalItems);

        var byStatus = await documents.GetPagedAsync(
            new TechnicalDocumentQuery { Status = TechnicalDocumentStatus.Approved },
            CancellationToken.None);

        Assert.Equal(approved.Id, Assert.Single(byStatus.Items).Id);

        var bySearch = await documents.GetPagedAsync(
            new TechnicalDocumentQuery { Search = "cálculo" },
            CancellationToken.None);

        Assert.NotEqual(blueprint.Id, Assert.Single(bySearch.Items).Id);
    }

    [Fact]
    public void Validators_RejectInvalidDocumentRequests()
    {
        var createValidator = new CreateTechnicalDocumentRequestValidator();

        var invalidCreate = createValidator.Validate(
            new CreateTechnicalDocumentRequest(
                " ",
                new string('x', 2001),
                (TechnicalDocumentType)99,
                null,
                null,
                null,
                " ",
                " ",
                new string('x', 151),
                -1L,
                0,
                null,
                new DateOnly(2026, 11, 10),
                new string('x', 2001)));

        Assert.False(invalidCreate.IsValid);
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "Title");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "Type");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "FileName");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "FileUrl");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "FileSizeBytes");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "Version");
        Assert.Contains(invalidCreate.Errors, error => error.PropertyName == "Target");

        var validCreate = createValidator.Validate(
            NewDocumentRequest(projectId: Guid.NewGuid()));

        Assert.True(validCreate.IsValid);

        var statusValidator = new SetTechnicalDocumentStatusRequestValidator();

        var invalidStatus = statusValidator.Validate(
            new SetTechnicalDocumentStatusRequest(
                TechnicalDocumentStatus.Draft, null, null));

        Assert.False(invalidStatus.IsValid);

        var missingApprover = statusValidator.Validate(
            new SetTechnicalDocumentStatusRequest(
                TechnicalDocumentStatus.Approved, null, null));

        Assert.False(missingApprover.IsValid);
        Assert.Contains(
            missingApprover.Errors,
            error => error.PropertyName == "ApprovedByWorkerId");

        var validApproval = statusValidator.Validate(
            new SetTechnicalDocumentStatusRequest(
                TechnicalDocumentStatus.Approved, Guid.NewGuid(), null));

        Assert.True(validApproval.IsValid);

        var validObsolete = statusValidator.Validate(
            new SetTechnicalDocumentStatusRequest(
                TechnicalDocumentStatus.Obsolete, null, "Reemplazado"));

        Assert.True(validObsolete.IsValid);
    }
}
