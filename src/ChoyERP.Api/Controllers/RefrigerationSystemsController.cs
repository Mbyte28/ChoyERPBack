using ChoyERP.Api.Authorization;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Common.Security;
using ChoyERP.Application.Features.Engineering;
using ChoyERP.Application.Features.Engineering.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChoyERP.Api.Controllers;

/// <summary>
/// Sistemas de refrigeración diseñados por ingeniería, sus componentes y su
/// vínculo con proyectos e instalaciones.
/// </summary>
[ApiController]
[Authorize]
[Route("api/engineering/systems")]
[Produces("application/json")]
public sealed class RefrigerationSystemsController(
    RefrigerationSystemService systemService) : ControllerBase
{
    /// <summary>
    /// Lista sistemas con paginación, búsqueda y filtros por proyecto, cliente,
    /// instalación, estado, tipo y responsable.
    /// </summary>
    [HttpGet]
    [HasPermission(Permissions.Engineering.Read)]
    [ProducesResponseType<PagedResult<RefrigerationSystemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<RefrigerationSystemDto>>> GetAll(
        [FromQuery] RefrigerationSystemQuery query,
        CancellationToken cancellationToken) =>
        Ok(await systemService.GetPagedAsync(query, cancellationToken));

    /// <summary>Obtiene un sistema con sus componentes y el número de documentos.</summary>
    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Engineering.Read)]
    [ProducesResponseType<RefrigerationSystemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RefrigerationSystemDto>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await systemService.GetByIdAsync(id, cancellationToken));

    /// <summary>
    /// Registra el diseño de un sistema sobre un proyecto. El código se genera
    /// automáticamente con el prefijo SYS- y el sistema inicia en borrador.
    /// </summary>
    [HttpPost]
    [HasPermission(Permissions.Engineering.Create)]
    [ProducesResponseType<RefrigerationSystemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RefrigerationSystemDto>> Create(
        [FromBody] CreateRefrigerationSystemRequest request,
        CancellationToken cancellationToken)
    {
        var system = await systemService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = system.Id }, system);
    }

    /// <summary>Edita la ficha técnica del sistema y su instalación asociada.</summary>
    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Engineering.Update)]
    [ProducesResponseType<RefrigerationSystemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RefrigerationSystemDto>> Update(
        Guid id,
        [FromBody] UpdateRefrigerationSystemRequest request,
        CancellationToken cancellationToken) =>
        Ok(await systemService.UpdateAsync(id, request, cancellationToken));

    /// <summary>
    /// Cambia el estado del sistema. La aprobación exige al menos un componente
    /// y la instalación exige indicar la instalación donde se montó.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [HasPermission(Permissions.Engineering.Approve)]
    [ProducesResponseType<RefrigerationSystemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RefrigerationSystemDto>> SetStatus(
        Guid id,
        [FromBody] SetRefrigerationSystemStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await systemService.SetStatusAsync(id, request, cancellationToken));

    /// <summary>
    /// Agrega un componente al sistema. Solo se permite mientras el diseño está
    /// en borrador o en elaboración.
    /// </summary>
    [HttpPost("{id:guid}/components")]
    [HasPermission(Permissions.Engineering.Update)]
    [ProducesResponseType<RefrigerationSystemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RefrigerationSystemDto>> AddComponent(
        Guid id,
        [FromBody] CreateSystemComponentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await systemService.AddComponentAsync(id, request, cancellationToken));

    /// <summary>Edita un componente del sistema.</summary>
    [HttpPut("{id:guid}/components/{componentId:guid}")]
    [HasPermission(Permissions.Engineering.Update)]
    [ProducesResponseType<RefrigerationSystemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RefrigerationSystemDto>> UpdateComponent(
        Guid id,
        Guid componentId,
        [FromBody] UpdateSystemComponentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await systemService.UpdateComponentAsync(
            id, componentId, request, cancellationToken));

    /// <summary>Quita un componente del sistema mientras el diseño lo permita.</summary>
    [HttpDelete("{id:guid}/components/{componentId:guid}")]
    [HasPermission(Permissions.Engineering.Update)]
    [ProducesResponseType<RefrigerationSystemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RefrigerationSystemDto>> RemoveComponent(
        Guid id,
        Guid componentId,
        CancellationToken cancellationToken) =>
        Ok(await systemService.RemoveComponentAsync(id, componentId, cancellationToken));
}
