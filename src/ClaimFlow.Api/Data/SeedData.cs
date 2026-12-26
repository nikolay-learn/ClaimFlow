using System.Reflection.Metadata;
using ClaimFlow.Api.Domain;

namespace ClaimFlow.Api.Data;

public static class SeedData
{
    // For development, name should also match to one inside user secrets
    public static class Names
    {
        public const string Adjuster = "adjuster-1";
        public const string Customer1 = "customer-1";
        public const string Customer2 = "customer-2";
        public const string Customer3 = "customer-3";
    }

    public static IEnumerable<Policy> Policies()
    {
        yield return new Policy
        {
            PolicyNumber = "POL-654321",
            ProductLine = ProductLine.Motor,
            HolderName = "Driver Petrovich",
            HolderUserId = Names.Customer1,
            CoverageLimit = 7600,
            Deductible = 13,
            StartDate = DateOnly.MinValue,
            EndDate = DateOnly.MaxValue,
        };

        yield return new Policy
        {
            PolicyNumber = "POL-123456",
            ProductLine = ProductLine.Motor,
            HolderName = "Driver Petrovich",
            HolderUserId = Names.Customer1,
            CoverageLimit = 7600,
            Deductible = 13,
            StartDate = DateOnly.MinValue,
            EndDate = DateOnly.MaxValue,
        };

        yield return new Policy
        {
            PolicyNumber = "POL-300555",
            ProductLine = ProductLine.Home,
            HolderName = "Mariah Carry",
            HolderUserId = Names.Customer2,
            CoverageLimit = 10000,
            Deductible = 300,
            StartDate = DateOnly.MinValue,
            EndDate = DateOnly.MaxValue,
        };

        yield return new Policy
        {
            PolicyNumber = "POL-420017",
            ProductLine = ProductLine.Travel,
            HolderName = "Lucky Luck",
            HolderUserId = Names.Customer3,
            CoverageLimit = 777,
            Deductible = 6,
            StartDate = DateOnly.MinValue,
            EndDate = DateOnly.MaxValue,
        };
    }

    public static IEnumerable<Policy> PoliciesForUser(string userId)
    {
        return Policies().Where(p => p.HolderUserId == userId);
    }

    public static IEnumerable<Claim> Claims()
    {
        var windshield = new Claim
        {
            PolicyNumber = "POL-654321",
            LossDescription = "Cracked window by a flying stone",
            ClaimedAmount = 480.00m,
            IncidentDate = new DateOnly(2026, 9, 14),
            SubmittedBy = Names.Customer1,
        };
        windshield.Approve(Names.Adjuster, "Standard glass repair");
        yield return windshield;

        var bumper = new Claim
        {
            PolicyNumber = "POL-654321",
            LossDescription = "Rear bumper damaged in a parking lot",
            ClaimedAmount = 1_250.00m,
            IncidentDate = new DateOnly(2026, 10, 20),
            SubmittedBy = Names.Customer1,
        };
        bumper.StartReview(Names.Adjuster);
        yield return bumper;

        var flood = new Claim
        {
            PolicyNumber = "POL-300555",
            LossDescription = "Basement flooded after a burst pipe",
            ClaimedAmount = 7_900.00m,
            IncidentDate = new DateOnly(2026, 8, 2),
            SubmittedBy = Names.Adjuster,
        };
        flood.Reject(Names.Adjuster, "Pipe damage from lack of maintenance is excluded");
        yield return flood;

        yield return new Claim
        {
            PolicyNumber = "POL-420017",
            LossDescription = "Laptop stolen from a locked car",
            ClaimedAmount = 2_100.00m,
            IncidentDate = new DateOnly(2026, 10, 1),
            SubmittedBy = Names.Customer2,
        };

        yield return new Claim
        {
            PolicyNumber = "POL-300555",
            LossDescription = "Roof tiles blown off during a storm",
            ClaimedAmount = 3_400.00m,
            IncidentDate = new DateOnly(2026, 10, 11),
            SubmittedBy = Names.Customer3,
        };
    }
}
