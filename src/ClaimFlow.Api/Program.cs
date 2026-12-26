using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Domain;
using ClaimFlow.Api.Features.Claims;
using ClaimFlow.Api.Features.Policies;
using ClaimFlow.Api.Infrastructure;
using ClaimFlow.Api.Infrastructure.Health;
using ClaimFlow.Api.Security;
using Microsoft.CodeAnalysis.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Kestrel limits (OWASP API4, API8): no claim needs a 30 MB JSON body (documents go to S3,
// lesson 46), and the Server header only tells attackers what to look up.
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.Limits.MaxRequestBodySize = 64 * 1024;
    kestrel.AddServerHeader = false;
});
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter())
);
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddValidation();
builder.Services.AddExceptionHandler<ClaimRuleExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddLogging();

builder.Services.AddAuthentication("Bearer").AddJwtBearer();
builder
    .Services.AddAuthorizationBuilder() //
    .AddPolicy(AuthPolicies.AdjusterOnly, policy => policy.RequireRole(AppRoles.Adjuster));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder
    .Services.AddOptions<ClaimRulesOptions>() //
    .BindConfiguration(ClaimRulesOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

var healthChecks = builder.Services.AddHealthChecks();

string? claimsDb = builder.Configuration.GetConnectionString("ClaimsDb");
bool useDatabase = !string.IsNullOrWhiteSpace(claimsDb);
if (useDatabase)
{
    builder.Services.AddDbContext<ClaimFlowDbContext>(options =>
        options
            .UseNpgsql(claimsDb) //
            .AddInterceptors(new TimestampPrecisionInterceptor())
    );
    builder.Services.AddScoped<IClaimRepository, EfClaimRepository>();
    builder.Services.AddScoped<IPolicyRepository, EfPolicyRepository>();

    healthChecks.AddCheck<DatabaseHealthCheck>(
        "database",
        tags: [ServiceDefaultsExtensions.ReadyTag],
        timeout: TimeSpan.FromSeconds(3)
    );
}
else
{
    builder.Services.AddSingleton<IClaimRepository, InMemoryClaimRepository>();
    builder.Services.AddSingleton<IPolicyRepository, InMemoryPolicyRepository>();
}

builder.Services.AddApiProtection(builder.Configuration);
builder
    .Services.AddOptions<ApiProtectionOptions>() //
    .BindConfiguration(ApiProtectionOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.AddServiceDefaults();

builder
    .Services.AddOptions<DatabaseOptions>()
    .BindConfiguration(DatabaseOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

app.Logger.StorageSelected(useDatabase ? "PostgreSQL" : "in-memory");

var databaseOptions =
    app.Configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() //
    ?? new DatabaseOptions();
if (useDatabase)
{
    await DatabaseInitializer.InitializeAsync(app.Services, databaseOptions);
}

app.UseMiddleware<RequestTimingMiddleware>();
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseSecurityHeaders();
app.UseCors(ApiProtection.FrontendCorsPolicy);
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    app.MapGet(
        "/debug/config-sources",
        (IConfiguration config) => ((IConfigurationRoot)config).Providers.Select(p => p.ToString()).ToList()
    );
}

app.MapGet("/", () => "ClaimFlow API is running");
app.MapGet(
    "/settings",
    (IOptions<ClaimRulesOptions> claimRulesOptions, IOptions<ApiProtectionOptions> apiProtectionOptions) =>
    {
        return new Dictionary<string, object>
        {
            [ClaimRulesOptions.SectionName] = claimRulesOptions,
            [ApiProtectionOptions.SectionName] = apiProtectionOptions,
        };
    }
);

app.MapClaimEndpoints();
app.MapPolicyEndpoints();
app.MapDefaultEndpoints();

// app.MapClaimFlowHealthChecks();

app.Run();
