using Domain.Allocation;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Allocation;

internal sealed class PreferenceItemConfiguration : IEntityTypeConfiguration<PreferenceItem>
{
    public void Configure(EntityTypeBuilder<PreferenceItem> builder)
    {
        builder.ToTable("preference_items", Schemas.Allocation);
        builder.HasKey(item => item.Id);

        builder.Property(item => item.SemanticScore).HasPrecision(5, 4);

        // The rank has no unique index: swapping two ranks in one save would violate it.
        builder.HasIndex(item => new { item.PreferenceListId, item.SupervisorId }).IsUnique();

        builder.References<PreferenceItem, SupervisorProfile>(item => item.SupervisorId);
    }
}
