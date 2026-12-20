using Dms.Core.Interfaces;
using Dms.Core.Models;
using Dms.Core.Queries;
using Dms.Web.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dms.Web.Controllers;

/// <summary>
/// Shared HTTP actions for simple entities. Every signed-in user can read; only admins can write.
/// Documents and versions have their own rules and deliberately do not inherit from this class.
/// </summary>
[ApiController]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public abstract class CrudController<TReadDto, TCreateDto, TUpdateDto>(
    ICrudService<TReadDto, TCreateDto, TUpdateDto> service,
    IValidator<PageQuery> pageValidator,
    IValidator<TCreateDto> createValidator,
    IValidator<TUpdateDto> updateValidator,
    IValidator<RowVersionRequest> deleteValidator) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<TReadDto>> GetPage([FromQuery] PageQuery query, CancellationToken cancellationToken)
    {
        await pageValidator.ValidateAndThrowAsync(query, cancellationToken);
        return await service.GetPageAsync(query, cancellationToken);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<TReadDto> GetById(Guid id, CancellationToken cancellationToken) =>
        service.GetByIdAsync(id, cancellationToken);

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TReadDto>> Create(TCreateDto dto, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(dto, cancellationToken);
        var id = await service.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, await service.GetByIdAsync(id, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<TReadDto> Update(Guid id, TUpdateDto dto, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(dto, cancellationToken);
        await service.UpdateAsync(id, dto, cancellationToken);
        return await service.GetByIdAsync(id, cancellationToken);
    }

    /// <summary>The concurrency token is sent as the URL-encoded query parameter "rowVersion".</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromQuery] RowVersionRequest request,
        CancellationToken cancellationToken)
    {
        await deleteValidator.ValidateAndThrowAsync(request, cancellationToken);
        await service.DeleteAsync(id, request.RowVersion, cancellationToken);
        return NoContent();
    }
}
