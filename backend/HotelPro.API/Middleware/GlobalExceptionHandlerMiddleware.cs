using System.Net;
using System.Text.Json;
using FluentValidation;
using HotelPro.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelPro.API.Middleware;

public sealed class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var problemDetails = new ProblemDetails
        {
            Instance = context.Request.Path
        };

        switch (exception)
        {
            case ValidationException validationEx:
                problemDetails.Status = (int)HttpStatusCode.BadRequest;
                problemDetails.Title = "Validation Failed";
                problemDetails.Detail = "One or more validation errors occurred.";
                problemDetails.Extensions["errors"] = validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray());
                break;

            case DomainException domainEx:
                problemDetails.Status = domainEx.StatusCode;
                problemDetails.Title = domainEx.ErrorCode;
                problemDetails.Detail = domainEx.Message;
                break;

            case DbUpdateConcurrencyException:
                problemDetails.Status = (int)HttpStatusCode.Conflict;
                problemDetails.Title = "CONCURRENCY_CONFLICT";
                problemDetails.Detail = "The record was modified by another user. Please refresh and try again.";
                break;

            default:
                _logger.LogError(exception, "Unhandled exception occurred during request {Path}", context.Request.Path);
                problemDetails.Status = (int)HttpStatusCode.InternalServerError;
                problemDetails.Title = "INTERNAL_SERVER_ERROR";
                problemDetails.Detail = _environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred. Please contact support.";
                break;
        }

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = problemDetails.Status ?? (int)HttpStatusCode.InternalServerError;
        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails));
    }
}
