using Domain.Structure;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Users;

internal sealed class AdminProfileConfiguration : IEntityTypeConfiguration<AdminProfile>
{
    public void Configure(EntityTypeBuilder<AdminProfile> builder)
    {
        builder.PrimitiveCollection(admin => admin.Permissions)
            .ElementType(permission => permission.HasConversion<string>());

        builder.References<AdminProfile, OrganizationalUnit>(admin => admin.ScopeUnitId);
    }
}
