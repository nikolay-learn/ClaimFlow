using System.ComponentModel;
using ClaimFlow.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Data.Configurations;

public sealed class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable(
            "policies",
            table =>
            {
                table.HasCheckConstraint("ck_policies_dates", "\"EndDate\" >= \"StartDate\"");
                table.HasCheckConstraint("ck_policies_money", "\"Deductible\" >= 0 AND \"CoverageLimit\" > 0");
            }
        );

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.PolicyNumber).HasMaxLength(10).IsRequired();
        builder.HasAlternateKey(p => p.PolicyNumber);

        builder.Property(p => p.HolderName).HasMaxLength(200).IsRequired();
        builder.Property(p => p.HolderUserId).HasMaxLength(128).IsRequired();
        builder.Property(p => p.ProductLine).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Deductible).HasPrecision(18, 2);
        builder.Property(p => p.CoverageLimit).HasPrecision(18, 2);
    }
}
