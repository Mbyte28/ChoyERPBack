using ChoyERP.Api.Authorization;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Common.Security;
using ChoyERP.Application.Features.Engineering;
using ChoyERP.Application.Features.Engineering.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChoyERP.Api.Controllers;

/// <summary>
/// Documentación técnica de proyectos, instalaciones y sistemas de
/// refrigeración: planos, especificaciones, manuales e informes.
/// </summary>
[ApiController]
[Authorize]
[Route("api/engineering/documents")]
[Produces("application/json")]
public sealed class TechnicalDocumentsController(
    TechnicalDocumentService documentService) : ControllerBase
{
    /// <summary>
    /// Lista documentos con paginación, búsqueda y filtros por proyecto,
    /// instalación, sistema, tipo y estado.
    /// </summary>
    [HttpGet]
    [HasPermission(Permissions.TechnicalDocuments.Read)]
    [ProducesResponseType<PagedResult<TechnicalDocumentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TechnicalDocumentDto>>> GetAll(
        [FromQuery] TechnicalDocumentQuery query,
        CancellationToken cancellationToken) =>
        Ok(await documentService.GetPagedAsync(query, cancellationToken));

    /// <summary>Obtiene un documento con sus destinos y responsables.</summary>
    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.TechnicalDocuments.Read)]
    [ProducesResponseType<TechnicalDocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TechnicalDocumentDto>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await documentService.GetByIdAsync(id, cancellationToken));

    /// <summary>
    /// Registra los metadatos de un documento técnico y su ubicación. El código
    /// se genera automáticamente con el prefijo DOC- y el documento inicia en
    /// borrador.
    /// </summary>
    [HttpPost]
    [HasPermission(Permissions.TechnicalDocuments.Create)]
    [ProducesResponseType<TechnicalDocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TechnicalDocumentDto>> Create(
        [FromBody] CreateTechnicalDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var document = await documentService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = document.Id }, document);
    }

    /// <summary>Edita un documento mientras permanece en borrador.</summary>
    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.TechnicalDocuments.Update)]
    [ProducesResponseType<TechnicalDocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TechnicalDocumentDto>> Update(
        Guid id,
        [FromBody] UpdateTechnicalDocumentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await documentService.UpdateAsync(id, request, cancellationToken));

    /// <summary>
    /// Aprueba un documento en borrador o lo marca como obsoleto. La aprobación
    /// exige indicar el trabajador que la autoriza.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [HasPermission(Permissions.TechnicalDocuments.Approve)]
    [ProducesResponseType<TechnicalDocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TechnicalDocumentDto>> SetStatus(
        Guid id,
        [FromBody] SetTechnicalDocumentStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await documentService.SetStatusAsync(id, request, cancellationToken));
}
