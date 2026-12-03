using Fitplete.Application.Nutrition.Exceptions;
using Fitplete.Application.Cycle;
using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Account.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Errors;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public ApiExceptionHandler(
        ILogger<ApiExceptionHandler> logger,
        IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        int statusCode = exception switch
        {
            LoginLockedException => StatusCodes.Status429TooManyRequests,
            ArgumentException => StatusCodes.Status400BadRequest,

            UnauthorizedAccessException =>
                StatusCodes.Status401Unauthorized,

            FoodAccessDeniedException => StatusCodes.Status403Forbidden,
            RecipeAccessDeniedException => StatusCodes.Status403Forbidden,
            ExerciseAccessDeniedException => StatusCodes.Status403Forbidden,
            WorkoutTemplateAccessDeniedException => StatusCodes.Status403Forbidden,
            WorkoutSessionAccessDeniedException => StatusCodes.Status403Forbidden,
            WorkoutSessionConflictException => StatusCodes.Status409Conflict,
            WorkoutTemplateConflictException => StatusCodes.Status409Conflict,
            RecipeConflictException => StatusCodes.Status409Conflict,
            CycleConflictException => StatusCodes.Status409Conflict,

            KeyNotFoundException =>
                StatusCodes.Status404NotFound,

            InvalidOperationException error
                when error.Message == "Email is already registered."
                => StatusCodes.Status409Conflict,

            _ => StatusCodes.Status500InternalServerError
        };

        string title = statusCode switch
        {
            400 => "Bad Request",
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            409 => "Conflict",
            429 => "Too Many Requests",
            _ => "Internal Server Error"
        };

        string detail = statusCode switch
        {
            400 => exception.Message,
            401 => "Invalid credentials or session.",
            403 when exception is ExerciseAccessDeniedException => exception.Message,
            403 when exception is WorkoutTemplateAccessDeniedException => exception.Message,
            403 when exception is WorkoutSessionAccessDeniedException => exception.Message,
            403 when exception is RecipeAccessDeniedException =>
                "You can only change or delete recipes you created.",
            403 => "You can only change or delete foods you created.",
            404 => "The requested resource was not found.",
            409 => exception.Message,
            429 => exception.Message,
            _ => "An unexpected error occurred."
        };

        if (statusCode >= 500)
        {
            _logger.LogError(
                exception,
                "An unexpected API error occurred.");
        }

        httpContext.Response.StatusCode = statusCode;
        if (exception is LoginLockedException locked)
            httpContext.Response.Headers.RetryAfter = locked.RetryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path.ToString()
        };

        return await _problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = problemDetails
            });
    }
}
