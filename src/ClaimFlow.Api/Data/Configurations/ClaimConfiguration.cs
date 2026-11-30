using ClaimFlow.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimFlow.Api.Data.Configurations;

public sealed class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> builder)
    {
        builder.ToTable("claims", table => table.HasCheckConstraint("ck_claims_amount_positive", "\"ClaimedAmount\" > 0"));

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.PolicyNumber).HasMaxLength(10).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(2000).IsRequired();
        builder.Property(c => c.ClaimedAmount).HasPrecision(18, 2);
        builder.Property(c => c.IncidentDate);
        builder.Property(c => c.ReviewerNote).HasMaxLength(500);
        builder.Property(c => c.CreatedAt);

        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(c => c.Status);
        builder.HasIndex(c => c.PolicyNumber);
    }
}
