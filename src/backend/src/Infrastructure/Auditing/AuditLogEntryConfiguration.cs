using Domain.Auditing;
using Domain.Campaigns;
using Domain.Structure;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Auditing;

internal sealed class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    // The longest text form of an IPv6 address.
    private const int IpAddressLength = 45;

    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("audit_log_entries", Schemas.Auditing);
        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.EntityType).HasMaxLength(ColumnLengths.Name);
        builder.Property(entry => entry.IpAddress).HasMaxLength(IpAddressLength);
        builder.Property(entry => entry.RequestId).HasMaxLength(ColumnLengths.Name);
        builder.Property(entry => entry.CorrelationId).HasMaxLength(ColumnLengths.Name);

        builder.HasIndex(entry => entry.OccurredAt);
        builder.HasIndex(entry => new { entry.EntityType, entry.EntityId });
        builder.HasIndex(entry => entry.CorrelationId);

        builder.OwnsMany(entry => entry.Changes, change =>
        {
            change.ToTable("audit_field_changes", Schemas.Auditing);
            change.WithOwner().HasForeignKey("AuditLogEntryId");
            change.Property<long>("Id");
            change.HasKey("Id");

            change.Property(field => field.FieldName).HasMaxLength(ColumnLengths.Name);
            change.Property(field => field.OldValue).HasColumnType("jsonb");
            change.Property(field => field.NewValue).HasColumnType("jsonb");
        });

        builder.References<AuditLogEntry, UserAccount>(entry => entry.ActorId);
        builder.References<AuditLogEntry, UserAccount>(entry => entry.ImpersonatedUserId);
        builder.References<AuditLogEntry, AllocationCampaign>(entry => entry.CampaignId);
        builder.References<AuditLogEntry, OrganizationalUnit>(entry => entry.UnitId);
    }
}
