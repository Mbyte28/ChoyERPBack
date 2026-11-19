using ChoyERP.Api.Authorization;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Common.Security;
using ChoyERP.Application.Features.Maintenance;
using ChoyERP.Application.Features.Maintenance.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChoyERP.Api.Controllers;

/// <summary>Visitas técnicas a instalaciones e inspecciones de equipos instalados.</summary>
[ApiController]
[Authorize]
[Route("api/visits")]
[Produces("application/json")]
public sealed class VisitsController(TechnicalVisitService visitService) : ControllerBase
{
    /// <summary>
    /// Lista visitas técnicas con paginación, búsqueda y filtros por estado,
    /// motivo, cliente, instalación, responsable y fecha programada.
    /// </summary>
    [HttpGet]
    [HasPermission(Permissions.Visits.Read)]
    [ProducesResponseType<PagedResult<TechnicalVisitDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagedResult<TechnicalVisitDto>>> GetAll(
        [FromQuery] TechnicalVisitQuery query,
        CancellationToken cancellationToken) =>
        Ok(await visitService.GetPagedAsync(query, cancellationToken));

    /// <summary>Obtiene una visita con sus inspecciones y mediciones.</summary>
    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Visits.Read)]
    [ProducesResponseType<TechnicalVisitDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TechnicalVisitDto>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await visitService.GetByIdAsync(id, cancellationToken));

    /// <summary>
    /// Programa una visita sobre una instalación de un cliente activo. El
    /// código se genera automáticamente con el prefijo VIS-.
    /// </summary>
    [HttpPost]
    [HasPermission(Permissions.Visits.Create)]
    [ProducesResponseType<TechnicalVisitDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TechnicalVisitDto>> Create(
        [FromBody] CreateTechnicalVisitRequest request,
        CancellationToken cancellationToken)
    {
        var visit = await visitService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = visit.Id }, visit);
    }

    /// <summary>Edita una visita programada: motivo, fecha, responsable y notas.</summary>
    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Visits.Update)]
    [ProducesResponseType<TechnicalVisitDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TechnicalVisitDto>> Update(
        Guid id,
        [FromBody] UpdateTechnicalVisitRequest request,
        CancellationToken cancellationToken) =>
        Ok(await visitService.UpdateAsync(id, request, cancellationToken));

    /// <summary>
    /// Registra la inspección de un equipo dentro de la visita, con su resultado
    /// y mediciones manuales. Un equipo solo puede inspeccionarse una vez por visita.
    /// </summary>
    [HttpPost("{id:guid}/inspections")]
    [HasPermission(Permissions.Visits.Complete)]
    [ProducesResponseType<TechnicalVisitDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TechnicalVisitDto>> RecordInspection(
        Guid id,
        [FromBody] RecordInspectionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await visitService.RecordInspectionAsync(id, request, cancellationToken));

    /// <summary>
    /// Completa la visita registrando la fecha real y su resultado. Las visitas
    /// completadas o anuladas ya no se pueden editar.
    /// </summary>
    [HttpPost("{id:guid}/complete")]
    [HasPermission(Permissions.Visits.Complete)]
    [ProducesResponseType<TechnicalVisitDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TechnicalVisitDto>> Complete(
        Guid id,
        [FromBody] CompleteTechnicalVisitRequest request,
        CancellationToken cancellationToken) =>
        Ok(await visitService.CompleteAsync(id, request, cancellationToken));

    /// <summary>Anula una visita programada indicando el motivo.</summary>
    [HttpPost("{id:guid}/cancel")]
    [HasPermission(Permissions.Visits.Cancel)]
    [ProducesResponseType<TechnicalVisitDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TechnicalVisitDto>> Cancel(
        Guid id,
        [FromBody] CancelTechnicalVisitRequest request,
        CancellationToken cancellationToken) =>
        Ok(await visitService.CancelAsync(id, request, cancellationToken));
}
