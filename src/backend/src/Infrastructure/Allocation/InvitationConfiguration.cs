using Domain.Allocation;
using Domain.Campaigns;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Allocation;

internal sealed class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> builder)
    {
        builder.ToTable("invitations", Schemas.Allocation);
        builder.HasKey(invitation => invitation.Id);

        builder.HasRowVersion();

        builder.HasIndex(invitation => new { invitation.CampaignId, invitation.SupervisorId });
        builder.HasIndex(invitation => new { invitation.CampaignId, invitation.StudentId });

        builder.References<Invitation, AllocationCampaign>(invitation => invitation.CampaignId);
        builder.References<Invitation, SupervisorProfile>(invitation => invitation.SupervisorId);
        builder.References<Invitation, StudentProfile>(invitation => invitation.StudentId);
    }
}
