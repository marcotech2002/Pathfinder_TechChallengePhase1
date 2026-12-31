using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace TechChallengeWorkshop.Interface.Extensions;

public static class RateLimitingExtensions
{
    public const string TrackingPolicy = "tracking";

    // The public tracking lookup needs no sign-in, so it limits requests per client IP address.
    // Guessing a 256-bit token is already infeasible; the limit only keeps a client from flooding
    // the endpoint. Configurable through RateLimiting:Tracking:PermitLimit and WindowSeconds
    public static IServiceCollection AddTrackingRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue("RateLimiting:Tracking:PermitLimit", 10);
        var window = TimeSpan.FromSeconds(configuration.GetValue("RateLimiting:Tracking:WindowSeconds", 60));

        services.AddRateLimiter(options =>
        {
            options.AddPolicy(TrackingPolicy, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = window,
                    QueueLimit = 0
                }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

                await response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Muitas requisições",
                        Detail = "O limite de consultas foi atingido. Aguarde alguns instantes e tente novamente.",
                        Instance = context.HttpContext.Request.Path
                    },
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken: cancellationToken);
            };
        });

        return services;
    }
}
