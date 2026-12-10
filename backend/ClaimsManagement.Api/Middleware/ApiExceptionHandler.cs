using ClaimsManagement.Application;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimsManagement.Api.Middleware;

public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger, IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        int status = exception switch
        {
            AppException app => app.StatusCode,
            DbUpdateConcurrencyException => 409,
            DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 19 } } => 409,
            SqliteException { SqliteErrorCode: 5 or 6 } => 409,
            DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 5 or 6 } } => 409,
            _ => 500
        };
        string detail = exception is AppException known ? known.Message : status == 409
            ? "The claim changed or the operation conflicted. Refresh and try again."
            : "An unexpected error occurred. Please try again.";
        if (status == 500) logger.LogError(exception, "Unhandled API failure {TraceId}", context.TraceIdentifier);
        context.Response.StatusCode = status;
        await problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = status, Title = status == 500 ? "Server error" : "Request could not be completed", Detail = detail,
                Extensions = { ["traceId"] = context.TraceIdentifier } }
        });
        return true;
    }
}
