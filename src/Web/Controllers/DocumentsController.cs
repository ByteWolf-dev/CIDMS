using Dms.Core.Models;
using Dms.Core.Services;
using Dms.Web.Configuration;
using Dms.Web.DTOs;
using Dms.Web.Validators;
using FluentValidation;
using Mapster;
using Microsoft.AspNetCore.Mvc;

namespace Dms.Web.Controllers;

[ApiController]
[Route("api/documents")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public class DocumentsController(
    DocumentService documents,
    AuditService audit,
    TypeAdapterConfig mapping,
    IValidator<DocumentQuery> queryValidator,
    IValidator<UploadDocumentRequest> uploadValidator,
    IValidator<UpdateDocumentRequest> updateValidator,
    IValidator<UploadVersionRequest> versionValidator) : ControllerBase
{
    // One extra MiB for the other form fields and the multipart boundaries.
    private const int MaxRequestSizeBytes = PdfFileValidator.MaxFileSizeBytes + 1024 * 1024;

    /// <summary>Searches title and file name. Only returns what the caller may see.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<DocumentListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<PagedResult<DocumentListItem>> GetPage(
        [FromQuery] DocumentQuery query,
        CancellationToken cancellationToken)
    {
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);
        return await documents.GetPageAsync(query, User.ToCurrentUser(), cancellationToken);
    }

    /// <summary>Number of accessible documents per status, for the dashboard.</summary>
    [HttpGet("status-counts")]
    public Task<List<StatusCount>> GetStatusCounts(CancellationToken cancellationToken) =>
        documents.GetStatusCountsAsync(User.ToCurrentUser(), cancellationToken);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<DocumentDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<DocumentDetails> GetById(Guid id, CancellationToken cancellationToken) =>
        documents.GetAsync(id, User.ToCurrentUser(), cancellationToken);

    /// <summary>Uploads a PDF (at most 10 MiB) and creates the document with draft version 1.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxRequestSizeBytes)]
    [ProducesResponseType<DocumentDetails>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<DocumentDetails>> Create(
        [FromForm] UploadDocumentRequest request,
        CancellationToken cancellationToken)
    {
        await uploadValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = User.ToCurrentUser();
        var file = await request.File.ToUploadedFileAsync(cancellationToken);
        var input = new CreateDocument(request.Title, request.CategoryId, request.ChangeDescription, file);
        var id = await documents.CreateAsync(input, user, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, await documents.GetAsync(id, user, cancellationToken));
    }

    /// <summary>Changes title and category. Only the owner can do this.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<DocumentDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<DocumentDetails> Update(
        Guid id,
        UpdateDocumentRequest request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = User.ToCurrentUser();
        await documents.UpdateAsync(id, request.Adapt<UpdateDocument>(mapping), user, cancellationToken);
        return await documents.GetAsync(id, user, cancellationToken);
    }

    /// <summary>Version history, newest first, limited to versions the caller may see.</summary>
    [HttpGet("{id:guid}/versions")]
    [ProducesResponseType<List<VersionDetails>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<List<VersionDetails>> GetVersions(Guid id, CancellationToken cancellationToken) =>
        documents.GetVersionsAsync(id, User.ToCurrentUser(), cancellationToken);

    /// <summary>Uploads a changed PDF as the next draft version. Only the owner can do this.</summary>
    [HttpPost("{id:guid}/versions")]
    [RequestSizeLimit(MaxRequestSizeBytes)]
    [ProducesResponseType<VersionDetails>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<VersionDetails>> AddVersion(
        Guid id,
        [FromForm] UploadVersionRequest request,
        CancellationToken cancellationToken)
    {
        await versionValidator.ValidateAndThrowAsync(request, cancellationToken);

        var file = await request.File.ToUploadedFileAsync(cancellationToken);
        var version = await documents.AddVersionAsync(
            id, file, request.ChangeDescription, User.ToCurrentUser(), cancellationToken);
        return CreatedAtAction(nameof(GetVersions), new { id }, version);
    }

    /// <summary>Activity history, newest first.</summary>
    [HttpGet("{id:guid}/audit")]
    [ProducesResponseType<List<AuditEntry>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<List<AuditEntry>> GetAudit(Guid id, CancellationToken cancellationToken) =>
        audit.GetForDocumentAsync(id, User.ToCurrentUser(), cancellationToken);
}
