using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Interface.Middlewares;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            CustomerConflictException => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "A customer with conflicting unique data already exists."),
            CustomerHasDependenciesException => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "The customer cannot be deleted because related records exist."),
            EmptyCustomerNameException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Customer name is required."),
            NullCustomerDocumentException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Customer document is required."),
            EmptyCustomerPhoneException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Customer phone is required."),
            InvalidCustomerPhoneException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Customer phone must be a valid international number in E.164 format."),
            EmptyCustomerEmailException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Customer email is required."),
            InvalidCustomerEmailException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Customer email is invalid."),
            EmptyDocumentException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Document number is required."),
            InvalidDocumentTypeException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Document type is not supported."),
            InvalidDocumentNumberException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "Document number is invalid for the selected document type."),
            ValidationException => (
                StatusCodes.Status400BadRequest,
                "Validation failed",
                "One or more fields are invalid."),
            ConflictException conflict => (
                StatusCodes.Status409Conflict,
                "Conflict",
                conflict.Message),
            DomainException => (
                StatusCodes.Status400BadRequest,
                "Invalid request",
                "The submitted data violates a business rule."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal server error",
                "An unexpected error occurred.")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled API exception. TraceId: {TraceId}",
                httpContext.TraceIdentifier);
        }
        else
        {
            logger.LogInformation(
                "API request rejected with status {StatusCode}. TraceId: {TraceId}",
                status,
                httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            contentType: "application/problem+json",
            options: null,
            cancellationToken: cancellationToken);
        return true;
    }
}
