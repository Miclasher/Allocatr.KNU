using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Users;

internal sealed class AcademicProfileConfiguration : IEntityTypeConfiguration<AcademicProfile>
{
    public void Configure(EntityTypeBuilder<AcademicProfile> builder)
    {
        builder.HasLinks(profile => profile.Interests, "profile_interests", Schemas.Users);
    }
}
