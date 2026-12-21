using Domain.Allocation;
using Domain.Campaigns;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Allocation;

internal sealed class PreferenceListConfiguration : IEntityTypeConfiguration<PreferenceList>
{
    public void Configure(EntityTypeBuilder<PreferenceList> builder)
    {
        builder.ToTable("preference_lists", Schemas.Allocation);
        builder.HasKey(list => list.Id);

        builder.HasRowVersion();

        builder.HasIndex(list => new { list.CampaignId, list.StudentId }).IsUnique();

        builder.HasMany(list => list.Items)
            .WithOne()
            .HasForeignKey(item => item.PreferenceListId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.References<PreferenceList, AllocationCampaign>(list => list.CampaignId);
        builder.References<PreferenceList, StudentProfile>(list => list.StudentId);
    }
}
