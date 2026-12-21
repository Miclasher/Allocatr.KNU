using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Users;

internal sealed class SupervisorProfileConfiguration : IEntityTypeConfiguration<SupervisorProfile>
{
    public void Configure(EntityTypeBuilder<SupervisorProfile> builder)
    {
        builder.Property(supervisor => supervisor.Position).HasMaxLength(ColumnLengths.Name);
        builder.Property(supervisor => supervisor.AcademicDegree).HasMaxLength(ColumnLengths.Name);
        builder.Property(supervisor => supervisor.AcademicTitle).HasMaxLength(ColumnLengths.Name);

        builder.HasLinks(supervisor => supervisor.Departments, "supervisor_departments", Schemas.Users);
    }
}
