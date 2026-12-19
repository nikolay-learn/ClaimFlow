using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Tests;

namespace ClaimFlow.Api.Tests;

public abstract class BaseIntegrationTest(ClaimFlowApiFactory _factory) : IClassFixture<ClaimFlowApiFactory>
{
    protected static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = true,
    };
    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected static DateOnly DaysAgo(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-days);

    protected ClaimFlowApiFactory factory { get; init; } = _factory;
    private protected readonly HttpClient _adjuster = _factory.CreateClientAs(SeedData.Names.Adjuster, "adjuster");
    private protected readonly HttpClient _customer1 = _factory.CreateClientAs(SeedData.Names.Customer1, "customer-1");
    private protected readonly HttpClient _customer2 = _factory.CreateClientAs(SeedData.Names.Customer2, "customer-2");
}
