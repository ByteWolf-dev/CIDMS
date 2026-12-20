using System.Text.Json;
using Dms.Core.Data.Configurations;
using Dms.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Dms.Web.Middleware;

/// <summary>Turns every exception into one consistent ProblemDetails response.</summary>
public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    // SQL Server error numbers
    private const int UniqueConstraintViolation = 2627;
    private const int UniqueIndexViolation = 2601;
    private const int ConstraintViolation = 547;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = CreateProblem(exception);
        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unexpected error for {Path}", httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(
            problem, problem.GetType(), options: null, contentType: "application/problem+json", cancellationToken);
        return true;
    }

    private static ProblemDetails CreateProblem(Exception exception)
    {
        switch (exception)
        {
            case ValidationException validation:
                return ValidationProblem(GroupByField(validation));

            case InvalidInputException input:
                return ValidationProblem(new Dictionary<string, string[]> { [input.Field] = [input.Message] });

            case NotFoundException:
                return Problem(StatusCodes.Status404NotFound, "Not found", exception.Message);

            case ForbiddenException:
                return Problem(StatusCodes.Status403Forbidden, "Not allowed", exception.Message);

            case ConflictException:
                return Conflict(exception.Message);

            // Must come before DbUpdateException, because it is a subclass of it.
            case DbUpdateConcurrencyException:
                return Conflict("The record was changed by someone else. Reload it and try again.");

            case DbUpdateException { InnerException: SqlException sqlException }:
                return DatabaseProblem(sqlException);

            case BadHttpRequestException badRequest:
                return Problem(badRequest.StatusCode, "Invalid request", badRequest.Message);

            default:
                return UnexpectedError();
        }
    }

    /// <summary>A broken database rule is a conflict. Every other SQL error is unexpected.</summary>
    private static ProblemDetails DatabaseProblem(SqlException exception)
    {
        switch (exception.Number)
        {
            case UniqueConstraintViolation or UniqueIndexViolation:
                return DuplicateProblem(exception.Message);

            case ConstraintViolation when exception.Message.Contains("FK_"):
                return Conflict("The record is used by, or refers to, another record.");

            default:
                return UnexpectedError();
        }
    }

    /// <summary>SQL Server names the violated index in its message, which tells us what was duplicated.</summary>
    private static ProblemDetails DuplicateProblem(string sqlMessage)
    {
        if (sqlMessage.Contains(DocumentVersionConfiguration.UniqueHashIndex))
        {
            return Conflict("This file already exists as a version of this document.");
        }
        if (sqlMessage.Contains(DocumentVersionConfiguration.UniqueNumberIndex))
        {
            return Conflict("Another version was uploaded at the same time. Reload the document and try again.");
        }
        if (sqlMessage.Contains(CategoryConfiguration.UniqueNameIndex))
        {
            return Conflict("A category with this name already exists.");
        }

        return UnexpectedError();
    }

    /// <summary>Example: "title" -> ["A title is required."]</summary>
    private static Dictionary<string, string[]> GroupByField(ValidationException exception) =>
        exception.Errors
            .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());

    private static ProblemDetails Conflict(string detail) =>
        Problem(StatusCodes.Status409Conflict, "Conflict", detail);

    private static ProblemDetails UnexpectedError() =>
        Problem(StatusCodes.Status500InternalServerError, "Unexpected error", "Something went wrong on the server.");

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static HttpValidationProblemDetails ValidationProblem(Dictionary<string, string[]> errors) =>
        new(errors) { Status = StatusCodes.Status400BadRequest };
}
