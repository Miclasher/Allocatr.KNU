using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Users;

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("user_accounts", Schemas.Users);
        builder.HasKey(user => user.Id);

        builder.Property(user => user.CorpEmail)
            .HasConversion(email => email.Value, value => Email.FromStorage(value))
            .HasMaxLength(Email.MaxLength);
        builder.Property(user => user.FirstName).HasMaxLength(ColumnLengths.Name);
        builder.Property(user => user.LastName).HasMaxLength(ColumnLengths.Name);
        builder.Property(user => user.MiddleName).HasMaxLength(ColumnLengths.Name);

        builder.HasIndex(user => user.CorpEmail).IsUnique();

        builder.HasMany(user => user.Profiles)
            .WithOne()
            .HasForeignKey(profile => profile.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
