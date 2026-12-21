using Domain.Research;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Research;

internal sealed class ResearchInterestConfiguration : IEntityTypeConfiguration<ResearchInterest>
{
    public void Configure(EntityTypeBuilder<ResearchInterest> builder)
    {
        builder.ToTable("research_interests", Schemas.Research);
        builder.HasKey(interest => interest.Id);

        builder.Property(interest => interest.Label).HasMaxLength(ColumnLengths.Name);

        builder.HasIndex(interest => interest.Label).IsUnique();

        builder.References<ResearchInterest, ResearchInterest>(interest => interest.ParentId);
    }
}
