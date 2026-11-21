using ChoyERP.Application.Common.Exceptions;
using ChoyERP.Application.Common.Extensions;
using ChoyERP.Application.Common.Interfaces;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Features.Engineering.Dtos;
using ChoyERP.Domain.Entities.Engineering;
using Microsoft.EntityFrameworkCore;

namespace ChoyERP.Application.Features.Engineering;

public sealed class TechnicalDocumentService(
    IAppDbContext db,
    IAuditService auditService,
    IDateTimeProvider clock)
{
    public async Task<PagedResult<TechnicalDocumentDto>> GetPagedAsync(
        TechnicalDocumentQuery query,
        CancellationToken cancellationToken)
    {
        var documents = DocumentQueryWithDetails().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            documents = documents.Where(d =>
                d.Code.ToLower().Contains(search)
                || d.Title.ToLower().Contains(search)
                || (d.Description != null && d.Description.ToLower().Contains(search))
                || d.FileName.ToLower().Contains(search)
                || (d.Project != null
                    && (d.Project.Code.ToLower().Contains(search)
                        || d.Project.Name.ToLower().Contains(search)))
                || (d.Installation != null
                    && (d.Installation.Code.ToLower().Contains(search)
                        || d.Installation.Name.ToLower().Contains(search)))
                || (d.System != null
                    && (d.System.Code.ToLower().Contains(search)
                        || d.System.Name.ToLower().Contains(search))));
        }

        if (query.ProjectId is not null)
        {
            documents = documents.Where(d => d.ProjectId == query.ProjectId);
        }

        if (query.InstallationId is not null)
        {
            documents = documents.Where(d => d.InstallationId == query.InstallationId);
        }

        if (query.SystemId is not null)
        {
            documents = documents.Where(d => d.SystemId == query.SystemId);
        }

        if (query.Type is not null)
        {
            documents = documents.Where(d => d.Type == query.Type);
        }

        if (query.Status is not null)
        {
            documents = documents.Where(d => d.Status == query.Status);
        }

        documents = (query.SortBy?.ToLowerInvariant()) switch
        {
            "code" => query.SortDesc
                ? documents.OrderByDescending(d => d.Code)
                : documents.OrderBy(d => d.Code),
            "title" => query.SortDesc
                ? documents.OrderByDescending(d => d.Title).ThenBy(d => d.Code)
                : documents.OrderBy(d => d.Title).ThenBy(d => d.Code),
            "type" => query.SortDesc
                ? documents.OrderByDescending(d => d.Type).ThenBy(d => d.Code)
                : documents.OrderBy(d => d.Type).ThenBy(d => d.Code),
            "status" => query.SortDesc
                ? documents.OrderByDescending(d => d.Status).ThenBy(d => d.Code)
                : documents.OrderBy(d => d.Status).ThenBy(d => d.Code),
            "issueddate" => query.SortDesc
                ? documents.OrderByDescending(d => d.IssuedDate).ThenByDescending(d => d.Code)
                : documents.OrderBy(d => d.IssuedDate).ThenBy(d => d.Code),
            "project" => query.SortDesc
                ? documents.OrderByDescending(d => d.Project!.Code)
                : documents.OrderBy(d => d.Project!.Code),
            _ => query.SortDesc
                ? documents.OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Code)
                : documents.OrderBy(d => d.CreatedAt).ThenBy(d => d.Code),
        };

        var page = await documents.ToPagedResultAsync(query, cancellationToken);
        return new PagedResult<TechnicalDocumentDto>(
            page.Items.Select(document => document.ToDto()).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalItems);
    }

    public async Task<TechnicalDocumentDto> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var document = await GetDocumentOrThrowAsync(id, cancellationToken);
        return document.ToDto();
    }

    public async Task<TechnicalDocumentDto> CreateAsync(
        CreateTechnicalDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var targets = await EngineeringSupport.ResolveDocumentTargetsAsync(
            db,
            request.ProjectId,
            request.InstallationId,
            request.SystemId,
            cancellationToken);

        await EngineeringSupport.EnsureActiveWorkerAsync(
            db, request.IssuedByWorkerId, cancellationToken);

        var document = new TechnicalDocument
        {
            Code = await db.TechnicalDocuments
                .Select(d => d.Code)
                .NextSequentialCodeAsync("DOC-", cancellationToken),
            Title = request.Title.Trim(),
            Description = EngineeringSupport.TrimOrNull(request.Description),
            Type = request.Type,
            Status = TechnicalDocumentStatus.Draft,
            ProjectId = targets.Project?.Id,
            InstallationId = targets.Installation?.Id,
            SystemId = targets.System?.Id,
            FileName = request.FileName.Trim(),
            FileUrl = request.FileUrl.Trim(),
            ContentType = EngineeringSupport.TrimOrNull(request.ContentType),
            FileSizeBytes = request.FileSizeBytes,
            Version = request.Version ?? 1,
            IssuedByWorkerId = request.IssuedByWorkerId,
            IssuedDate = request.IssuedDate,
            Notes = EngineeringSupport.TrimOrNull(request.Notes),
        };

        db.TechnicalDocuments.Add(document);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.documents.created",
            nameof(TechnicalDocument),
            document.Id.ToString(),
            details:
                $"Documento: {document.Code} - {document.Title}. Tipo: {document.Type}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(document.Id, cancellationToken);
    }

    public async Task<TechnicalDocumentDto> UpdateAsync(
        Guid id,
        UpdateTechnicalDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var document = await GetDocumentOrThrowAsync(id, cancellationToken);

        if (document.Status != TechnicalDocumentStatus.Draft)
        {
            throw new ConflictException(
                "Solo se pueden editar documentos en borrador. "
                + "Los documentos aprobados u obsoletos conservan su versión.");
        }

        var targets = await EngineeringSupport.ResolveDocumentTargetsAsync(
            db,
            request.ProjectId,
            request.InstallationId,
            request.SystemId,
            cancellationToken);

        await EngineeringSupport.EnsureActiveWorkerAsync(
            db, request.IssuedByWorkerId, cancellationToken);

        document.Title = request.Title.Trim();
        document.Description = EngineeringSupport.TrimOrNull(request.Description);
        document.Type = request.Type;
        document.ProjectId = targets.Project?.Id;
        document.InstallationId = targets.Installation?.Id;
        document.SystemId = targets.System?.Id;
        document.FileName = request.FileName.Trim();
        document.FileUrl = request.FileUrl.Trim();
        document.ContentType = EngineeringSupport.TrimOrNull(request.ContentType);
        document.FileSizeBytes = request.FileSizeBytes;
        document.Version = request.Version ?? document.Version;
        document.IssuedByWorkerId = request.IssuedByWorkerId;
        document.IssuedDate = request.IssuedDate;
        document.Notes = EngineeringSupport.TrimOrNull(request.Notes);

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.documents.updated",
            nameof(TechnicalDocument),
            document.Id.ToString(),
            details: $"Documento actualizado: {document.Code} - {document.Title}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(document.Id, cancellationToken);
    }

    public async Task<TechnicalDocumentDto> SetStatusAsync(
        Guid id,
        SetTechnicalDocumentStatusRequest request,
        CancellationToken cancellationToken)
    {
        var document = await GetDocumentOrThrowAsync(id, cancellationToken);

        EngineeringSupport.ValidateDocumentStatus(request.Status);

        if (document.Status == request.Status)
        {
            return document.ToDto();
        }

        if (document.Status == TechnicalDocumentStatus.Obsolete)
        {
            throw new ConflictException(
                "El documento está obsoleto y no admite nuevos cambios de estado.");
        }

        var today = EngineeringSupport.Today(clock);

        if (request.Status == TechnicalDocumentStatus.Approved)
        {
            if (document.Status != TechnicalDocumentStatus.Draft)
            {
                throw new ConflictException(
                    "Solo se puede aprobar un documento en borrador.");
            }

            if (request.ApprovedByWorkerId is null)
            {
                throw new ValidationAppException(new Dictionary<string, string[]>
                {
                    ["ApprovedByWorkerId"] =
                    [
                        "El trabajador que aprueba el documento es obligatorio.",
                    ],
                });
            }

            await EngineeringSupport.EnsureActiveWorkerAsync(
                db, request.ApprovedByWorkerId, cancellationToken);

            document.ApprovedByWorkerId = request.ApprovedByWorkerId;
            document.ApprovedDate = today;
        }

        document.Status = request.Status;

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            document.Notes = request.Notes.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.LogAsync(
            "engineering.documents.status_changed",
            nameof(TechnicalDocument),
            document.Id.ToString(),
            details: $"Documento {document.Code} pasó a estado {document.Status}.",
            cancellationToken: cancellationToken);

        return await GetByIdAsync(document.Id, cancellationToken);
    }

    private IQueryable<TechnicalDocument> DocumentQueryWithDetails() =>
        db.TechnicalDocuments
            .Include(d => d.Project)
            .Include(d => d.Installation)
            .Include(d => d.System)
            .Include(d => d.IssuedByWorker)
            .Include(d => d.ApprovedByWorker);

    private async Task<TechnicalDocument> GetDocumentOrThrowAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await DocumentQueryWithDetails()
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
        ?? throw new NotFoundException("Documento técnico", id);
}
