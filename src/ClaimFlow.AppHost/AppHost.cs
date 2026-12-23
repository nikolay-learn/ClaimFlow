// The whole ClaimFlow system for development, expressed in C#. Compare with compose.yml
var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder //
    .AddPostgres("postgres")
    .WithDataVolume("claimflow-aspire-db")
    .WithPgAdmin();

var claimsDb = postgres.AddDatabase("ClaimsDb", databaseName: "claimflow");

builder //
    .AddDotnetProject("api", "../ClaimFlow.Api/ClaimFlow.Api.csproj")
    .WithReference(claimsDb)
    .WaitFor(claimsDb)
    .WithHttpHealthCheck("/health/ready");

builder.Build().Run();
