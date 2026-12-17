using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using TaskManager.Api.Application.Exceptions;

namespace TaskManager.Api.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            logger.LogWarning(ex, "Handled application exception {ErrorCode}: {Message}", ex.ErrorCode, ex.Message);
            await WriteProblemAsync(context, ex.StatusCode, ex.ErrorCode, ex.Message);
        }
        catch (OracleException ex) when (ex.Number == 1)
        {
            // ORA-00001: unique constraint violated
            logger.LogWarning(ex, "Oracle unique constraint violation");
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, "UNIQUE_CONSTRAINT_VIOLATION",
                "A record with the same unique value already exists.");
        }
        catch (OracleException ex)
        {
            logger.LogError(ex, "Oracle database error ORA-{OracleErrorNumber}", ex.Number);
            var detail = environment.IsDevelopment()
                ? $"Database error (ORA-{ex.Number}): {ex.Message}"
                : "A database error occurred while processing your request.";
            await WriteProblemAsync(context, StatusCodes.Status503ServiceUnavailable, "DATABASE_ERROR", detail);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception while processing {Method} {Path}",
                context.Request.Method, context.Request.Path);
            var detail = environment.IsDevelopment()
                ? ex.Message
                : "An unexpected error occurred. Please try again later.";
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "INTERNAL_SERVER_ERROR", detail);
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, int statusCode, string errorCode, string detail)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = errorCode,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
