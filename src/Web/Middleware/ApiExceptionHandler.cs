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

    private static ProblemDetails CreateProblem(Exception exception) => exception switch
    {
        ValidationException validation => ValidationProblem(validation.Errors
            .GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray())),
        InvalidInputException input => ValidationProblem(new Dictionary<string, string[]>
        {
            [input.Field] = [input.Message]
        }),
        NotFoundException => Problem(StatusCodes.Status404NotFound, "Not found", exception.Message),
        ForbiddenException => Problem(StatusCodes.Status403Forbidden, "Not allowed", exception.Message),
        ConflictException => Problem(StatusCodes.Status409Conflict, "Conflict", exception.Message),
        DbUpdateConcurrencyException => Problem(StatusCodes.Status409Conflict, "Conflict",
            "The record was changed by someone else. Reload it and try again."),
        DbUpdateException { InnerException: SqlException sql } when ConflictMessage(sql) is { } message =>
            Problem(StatusCodes.Status409Conflict, "Conflict", message),
        BadHttpRequestException badRequest => Problem(badRequest.StatusCode, "Invalid request", badRequest.Message),
        _ => Problem(StatusCodes.Status500InternalServerError, "Unexpected error", "Something went wrong on the server.")
    };

    /// <summary>Returns a message for expected constraint violations and null for every other SQL error.</summary>
    private static string? ConflictMessage(SqlException exception)
    {
        if (exception.Number is UniqueConstraintViolation or UniqueIndexViolation)
        {
            if (exception.Message.Contains(DocumentVersionConfiguration.UniqueHashIndex))
            {
                return "This file already exists as a version of this document.";
            }
            if (exception.Message.Contains(DocumentVersionConfiguration.UniqueNumberIndex))
            {
                return "Another version was uploaded at the same time. Reload the document and try again.";
            }
            if (exception.Message.Contains(CategoryConfiguration.UniqueNameIndex))
            {
                return "A category with this name already exists.";
            }
        }

        return exception.Number == ConstraintViolation && exception.Message.Contains("FK_")
            ? "The record is used by, or refers to, another record."
            : null;
    }

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static HttpValidationProblemDetails ValidationProblem(Dictionary<string, string[]> errors) =>
        new(errors) { Status = StatusCodes.Status400BadRequest };
}
