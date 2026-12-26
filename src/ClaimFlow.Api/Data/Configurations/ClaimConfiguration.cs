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
        builder.Property(c => c.LossDescription).HasMaxLength(2000).IsRequired();
        builder.Property(c => c.ClaimedAmount).HasPrecision(18, 2);
        builder.Property(c => c.IncidentDate);
        builder.Property(c => c.ReviewerNote).HasMaxLength(500);
        builder.Property(c => c.CreatedAt);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property<uint>("Version").IsRowVersion();
        builder.Property(c => c.SubmittedBy).IsRequired().HasMaxLength(128);

        builder.HasIndex(c => c.Status);
        builder.HasIndex(c => c.PolicyNumber);
        builder.HasIndex(c => c.SubmittedBy);

        // Every claim must belong to an existing policy. The database enforces it with a
        // foreign key on PolicyNumber; the Claim class needs no navigation property for that.
        builder
            .HasOne<Policy>()
            .WithMany()
            .HasForeignKey(c => c.PolicyNumber)
            .HasPrincipalKey(p => p.PolicyNumber)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasMany(c => c.History) //
            .WithOne()
            .HasForeignKey(e => e.ClaimId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(c => c.Status != ClaimStatus.Deleted);
    }
}
