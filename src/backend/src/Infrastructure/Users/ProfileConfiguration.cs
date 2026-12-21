using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Users;

internal sealed class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable("profiles", Schemas.Users, table =>
            table.HasCheckConstraint("ck_profiles_gpa", "gpa BETWEEN 0 AND 100"));
        builder.HasKey(profile => profile.Id);

        builder.HasDiscriminator(profile => profile.Role)
            .HasValue<StudentProfile>(RoleType.Student)
            .HasValue<SupervisorProfile>(RoleType.Supervisor)
            .HasValue<AdminProfile>(RoleType.Admin);

        builder.HasIndex(profile => new { profile.UserId, profile.Role }).IsUnique();
    }
}
