using System.ComponentModel.DataAnnotations;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Domain;
using ClaimFlow.Api.Features.Claims;
using ClaimFlow.Api.Features.Policies;
using ClaimFlow.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter())
);
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddValidation();
builder.Services.AddExceptionHandler<ClaimRuleExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddLogging();

builder.Services.AddOptions<ClaimRulesOptions>().BindConfiguration(ClaimRulesOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();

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
}
else
{
    builder.Services.AddSingleton<IClaimRepository, InMemoryClaimRepository>();
    builder.Services.AddSingleton<IPolicyRepository, InMemoryPolicyRepository>();
}

var app = builder.Build();

app.Logger.StorageSelected(useDatabase ? "PostgreSQL" : "in-memory");

if (useDatabase && (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing")))
{
    await DatabaseInitializer.MigrateAndSeedAsync(app.Services);
}

app.UseMiddleware<RequestTimingMiddleware>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    app.MapGet("/debug/config-sources", (IConfiguration config) => ((IConfigurationRoot)config).Providers.Select(p => p.ToString()).ToList());
}

app.MapGet("/", () => "ClaimFlow API is running");
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", CheckedAt = DateTimeOffset.UtcNow }));
app.MapGet(
    "/version",
    () =>
        Results.Ok(
            new
            {
                name = "ClaimFlow",
                version = "0.1.0",
                environment = app.Environment.EnvironmentName,
            }
        )
);

app.MapGet(
    "/debug/boom",
    () =>
    {
        throw new InvalidOperationException("Database password is hunter2");
    }
);

app.MapClaimEndpoints();
app.MapPolicyEndpoints();

app.Run();
