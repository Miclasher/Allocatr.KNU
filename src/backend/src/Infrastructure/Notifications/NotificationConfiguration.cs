using Domain.Notifications;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Notifications;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications", Schemas.Notifications);
        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.Title).HasMaxLength(ColumnLengths.Name);
        builder.Property(notification => notification.Link).HasMaxLength(ColumnLengths.Link);
        builder.Property(notification => notification.Payload).HasColumnType("jsonb");

        builder.HasIndex(notification => new { notification.RecipientId, notification.CreatedAt });

        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(notification => notification.RecipientId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
