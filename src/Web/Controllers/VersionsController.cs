using System.Net.Mime;
using Dms.Core.Dtos;
using Dms.Core.Models;
using Dms.Core.Queries;
using Dms.Core.Services;
using Dms.Web.Configuration;
using Dms.Web.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dms.Web.Controllers;

[ApiController]
[Route("api/versions")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public class VersionsController(
    DocumentService documents,
    WorkflowService workflow,
    IValidator<PageQuery> pageValidator,
    IValidator<RowVersionRequest> rowVersionValidator,
    IValidator<RejectVersionRequest> rejectValidator) : ControllerBase
{
    private const string ReviewerRoles = RoleNames.Reviewer + "," + RoleNames.Admin;

    /// <summary>The review queue, oldest first.</summary>
    [HttpGet("pending")]
    [Authorize(Roles = ReviewerRoles)]
    [ProducesResponseType<PagedResult<VersionDetailsDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<PagedResult<VersionDetailsDto>> GetPending(
        [FromQuery] PageQuery query,
        CancellationToken cancellationToken)
    {
        await pageValidator.ValidateAndThrowAsync(query, cancellationToken);
        return await workflow.GetPendingAsync(query, cancellationToken);
    }

    [HttpGet("{id:guid}/download")]
    [ProducesResponseType<FileResult>(StatusCodes.Status200OK, MediaTypeNames.Application.Pdf)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var file = await documents.GetFileAsync(id, User.ToCurrentUser(), cancellationToken);
        return File(file.Content, MediaTypeNames.Application.Pdf, file.FileName);
    }

    /// <summary>Same file as download, but without a file name header, so the browser displays it.</summary>
    [HttpGet("{id:guid}/preview")]
    [ProducesResponseType<FileResult>(StatusCodes.Status200OK, MediaTypeNames.Application.Pdf)]
    public async Task<IActionResult> Preview(Guid id, CancellationToken cancellationToken)
    {
        var file = await documents.GetFileAsync(id, User.ToCurrentUser(), cancellationToken);
        return File(file.Content, MediaTypeNames.Application.Pdf);
    }

    /// <summary>Recalculates the SHA-256 hash of the stored file and compares it with the saved hash.</summary>
    [HttpGet("{id:guid}/integrity")]
    public Task<IntegrityResultDto> CheckIntegrity(Guid id, CancellationToken cancellationToken) =>
        documents.CheckIntegrityAsync(id, User.ToCurrentUser(), cancellationToken);

    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType<VersionDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<VersionDetailsDto> Submit(Guid id, RowVersionRequest request, CancellationToken cancellationToken)
    {
        await rowVersionValidator.ValidateAndThrowAsync(request, cancellationToken);
        return await workflow.SubmitAsync(id, request.RowVersion, User.ToCurrentUser(), cancellationToken);
    }

    /// <summary>Approves a pending version that somebody else uploaded.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = ReviewerRoles)]
    [ProducesResponseType<VersionDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<VersionDetailsDto> Approve(Guid id, RowVersionRequest request, CancellationToken cancellationToken)
    {
        await rowVersionValidator.ValidateAndThrowAsync(request, cancellationToken);
        return await workflow.ApproveAsync(id, request.RowVersion, User.ToCurrentUser(), cancellationToken);
    }

    /// <summary>Rejects a pending version that somebody else uploaded. A reason is required.</summary>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = ReviewerRoles)]
    [ProducesResponseType<VersionDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<VersionDetailsDto> Reject(
        Guid id,
        RejectVersionRequest request,
        CancellationToken cancellationToken)
    {
        await rejectValidator.ValidateAndThrowAsync(request, cancellationToken);
        return await workflow.RejectAsync(
            id, request.Reason, request.RowVersion, User.ToCurrentUser(), cancellationToken);
    }
}
