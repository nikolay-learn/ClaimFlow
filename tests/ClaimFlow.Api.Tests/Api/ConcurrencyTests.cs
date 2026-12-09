using System.Data;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Features.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests.Api;

public class ConcurrencyTests(ClaimFlowApiFactory factory) : IClassFixture<ClaimFlowApiFactory>
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient _adjuster = factory.CreateClientAs("adjuster-1", "adjuster");

    private static DateOnly DaysAgo(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-days);

    [Fact]
    public async Task Second_adjuster_saving_a_stale_claim_gets_a_concurrency_exception()
    {
        // Arrange: a fresh claim, loaded by two "adjusters" (two scopes = two DbContexts)
        var created = await _adjuster.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Burst pipe flooded the hallway", 1_800m, DaysAgo(1)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        await using var scopeA = factory.Services.CreateAsyncScope();
        await using var scopeB = factory.Services.CreateAsyncScope();
        var adjusterA = scopeA.ServiceProvider.GetRequiredService<IClaimRepository>();
        var adjusterB = scopeB.ServiceProvider.GetRequiredService<IClaimRepository>();

        var copyA = await adjusterA.FindAsync(claim!.Id, Ct);
        var copyB = await adjusterB.FindAsync(claim.Id, Ct);

        copyA!.Approve("Plumber's invoice matches");
        await adjusterA.SaveChangesAsync(Ct);
        copyB!.Reject("Looks like wear and tear");

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => adjusterB.SaveChangesAsync(Ct));
    }
}
