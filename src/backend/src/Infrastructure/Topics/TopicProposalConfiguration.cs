using Domain.Allocation;
using Domain.Topics;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Topics;

internal sealed class TopicProposalConfiguration : IEntityTypeConfiguration<TopicProposal>
{
    private const int TitleLength = 512;

    public void Configure(EntityTypeBuilder<TopicProposal> builder)
    {
        builder.ToTable("topic_proposals", Schemas.Topics);
        builder.HasKey(topic => topic.Id);

        builder.Property(topic => topic.TitleUa).HasMaxLength(TitleLength);
        builder.Property(topic => topic.TitleEn).HasMaxLength(TitleLength);
        builder.HasRowVersion();

        builder.HasIndex(topic => new { topic.AssignmentId, topic.Version }).IsUnique();

        builder.References<TopicProposal, Assignment>(topic => topic.AssignmentId);
        builder.References<TopicProposal, UserAccount>(topic => topic.ProposedById);
    }
}
