using Domain.Campaigns;
using Domain.Structure;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Campaigns;

internal sealed class AllocationCampaignConfiguration : IEntityTypeConfiguration<AllocationCampaign>
{
    public void Configure(EntityTypeBuilder<AllocationCampaign> builder)
    {
        builder.ToTable("campaigns", Schemas.Campaigns);
        builder.HasKey(campaign => campaign.Id);

        builder.Property(campaign => campaign.Title).HasMaxLength(ColumnLengths.Name);
        builder.Property(campaign => campaign.AcademicYear).HasMaxLength(ColumnLengths.Code);

        builder.HasMany(campaign => campaign.Stages)
            .WithOne()
            .HasForeignKey(stage => stage.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.References<AllocationCampaign, AdminProfile>(campaign => campaign.OrganizerId);
        builder.References<AllocationCampaign, EducationalProgram>(campaign => campaign.ProgramId);
    }
}
