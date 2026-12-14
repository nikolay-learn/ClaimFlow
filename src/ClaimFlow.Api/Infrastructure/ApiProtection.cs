using System.Globalization;
using System.Reflection.Metadata;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.CodeAnalysis.Options;
using Microsoft.Extensions.Options;

namespace ClaimFlow.Api.Infrastructure;

public static class ApiProtection
{
    public const string PerCallerPolicy = "per-caller";
    public const string FrontendCorsPolicy = "frontend-cors";
    public const string CreateClaimPolicy = "create-claim";

    public static IServiceCollection AddApiProtection(this IServiceCollection services, ConfigurationManager configuration)
    {
        var options = configuration.GetSection(ApiProtectionOptions.SectionName).Get<ApiProtectionOptions>() ?? new ApiProtectionOptions();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // One bucket per signed-in user; anonymous users share a bucket per IP address.
            limiter.AddPolicy(
                PerCallerPolicy,
                context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: PartitionKey(context),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = options.PermitLimit,
                            Window = TimeSpan.FromSeconds(options.WindowSeconds),
                            QueueLimit = 0, // refuse immediately instead of making caller to wait
                        }
                    )
            );

            limiter.AddPolicy(
                CreateClaimPolicy,
                context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: PartitionKey(context),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = options.CreateClaim.PermitLimit,
                            Window = TimeSpan.FromSeconds(options.CreateClaim.WindowSeconds),
                            QueueLimit = 0,
                        }
                    )
            );

            limiter.OnRejected = async (rejected, cancelationToken) =>
            {
                var http = rejected.HttpContext;
                if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    // tell to the client how much exactly to wait
                    http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                http.RequestServices //
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger(typeof(ApiProtection))
                    .RateLimited(PartitionKey(http));

                await http
                    .RequestServices.GetRequiredService<IProblemDetailsService>()
                    .WriteAsync(
                        new ProblemDetailsContext
                        {
                            HttpContext = http,
                            ProblemDetails = { Status = StatusCodes.Status429TooManyRequests, Title = "Too many requests" },
                        }
                    );
            };
        });

        // Which OTHER websites may call this API from a browser.
        // Tokens are sent in a header, not cookies, so no AllowAuthorization is needed.
        services.AddCors(cors =>
            cors.AddPolicy(
                FrontendCorsPolicy,
                policy =>
                    policy
                        .WithOrigins(options.AllowedOrigins)
                        .WithMethods("GET", "POST", "DELETE")
                        .WithHeaders("Authorization", "Content-Type", RequestTimingMiddleware.CorrelationHeader)
                        .WithExposedHeaders(RequestTimingMiddleware.CorrelationHeader, "Retry-After")
            )
        );

        // Strict-Transport-Security: browsers use HTTPS only for this host for a year
        services.AddHsts(hsts =>
        {
            hsts.MaxAge = TimeSpan.FromDays(365);
            hsts.IncludeSubDomains = true;
        });

        return services;
    }

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(
            async (context, next) =>
            {
                context.Response.OnStarting(() =>
                {
                    var headers = context.Response.Headers;
                    headers.XContentTypeOptions = "nosniff"; // dont guess content types
                    headers.XFrameOptions = "DENY"; // never render inside frame
                    headers["Referrer-Policy"] = "no-referrer"; // dont leak URLs to other sites
                    return Task.CompletedTask;
                });

                await next(context);
            }
        );

    private static string PartitionKey(HttpContext context) =>
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId
            ? $"user:{userId}" //
            : $"ip:{context.Connection.RemoteIpAddress}";
}
