using Domain.Allocation;
using Domain.Campaigns;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Allocation;

internal sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("assignments", Schemas.Allocation);
        builder.HasKey(assignment => assignment.Id);

        builder.HasRowVersion();

        // A student has at most one active assignment in a campaign.
        builder.HasIndex(assignment => new { assignment.CampaignId, assignment.StudentId })
            .IsUnique()
            .HasFilter($"status = '{nameof(AssignmentStatus.Active)}'");

        builder.References<Assignment, AllocationCampaign>(assignment => assignment.CampaignId);
        builder.References<Assignment, StudentProfile>(assignment => assignment.StudentId);
        builder.References<Assignment, SupervisorProfile>(assignment => assignment.SupervisorId);
        builder.References<Assignment, AdminProfile>(assignment => assignment.CorrectedById);
        builder.HasOne<Invitation>()
            .WithOne()
            .HasForeignKey<Assignment>(assignment => assignment.InvitationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PreferenceItem>()
            .WithOne()
            .HasForeignKey<Assignment>(assignment => assignment.PreferenceItemId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Assignment>()
            .WithOne()
            .HasForeignKey<Assignment>(assignment => assignment.ReplacesId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
