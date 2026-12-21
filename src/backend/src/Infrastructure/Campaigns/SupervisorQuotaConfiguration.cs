using Domain.Campaigns;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Campaigns;

internal sealed class SupervisorQuotaConfiguration : IEntityTypeConfiguration<SupervisorQuota>
{
    public void Configure(EntityTypeBuilder<SupervisorQuota> builder)
    {
        builder.ToTable("supervisor_quotas", Schemas.Campaigns, table =>
            table.HasCheckConstraint("ck_supervisor_quotas_slots", "filled_slots BETWEEN 0 AND approved_slots"));
        builder.HasKey(quota => quota.Id);

        builder.HasRowVersion();

        builder.HasIndex(quota => new { quota.CampaignId, quota.SupervisorId }).IsUnique();

        builder.HasOne<AllocationCampaign>()
            .WithMany()
            .HasForeignKey(quota => quota.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.References<SupervisorQuota, SupervisorProfile>(quota => quota.SupervisorId);
    }
}
