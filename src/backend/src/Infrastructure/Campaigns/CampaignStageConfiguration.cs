using Domain.Campaigns;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Campaigns;

internal sealed class CampaignStageConfiguration : IEntityTypeConfiguration<CampaignStage>
{
    public void Configure(EntityTypeBuilder<CampaignStage> builder)
    {
        builder.ToTable("campaign_stages", Schemas.Campaigns);
        builder.HasKey(stage => stage.Id);

        builder.HasRowVersion();

        builder.HasIndex(stage => new { stage.CampaignId, stage.Type }).IsUnique();
    }
}
