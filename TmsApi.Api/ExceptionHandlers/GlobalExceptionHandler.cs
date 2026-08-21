using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TmsApi.Api.ExceptionHandlers;


public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken ct)
    {

        var response = exception switch
        {

            ValidationException validationException =>
            (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "One or more fields are invalid. See errors for details.",
                (IDictionary<string, string[]>?)
                    validationException.Errors
                    .GroupBy(error => error.PropertyName)
                    .ToDictionary(
                        group => group.Key,
                        group => group
                            .Select(error => error.ErrorMessage)
                            .ToArray())
            ),


            _ =>
            (
                StatusCodes.Status500InternalServerError,
                "Server error",
                $"An unexpected error occurred. Trace ID: {httpContext.TraceIdentifier}",
                (IDictionary<string, string[]>?)null
            )
        };



        var status = response.Item1;
        var title = response.Item2;
        var detail = response.Item3;
        var errors = response.Item4;



        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception (trace={TraceId})",
                httpContext.TraceIdentifier);
        }



        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };



        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }



        httpContext.Response.StatusCode = status;

        httpContext.Response.ContentType =
            "application/problem+json";



        await httpContext.Response.WriteAsJsonAsync(
            problem,
            ct);



        return true;
    }
}