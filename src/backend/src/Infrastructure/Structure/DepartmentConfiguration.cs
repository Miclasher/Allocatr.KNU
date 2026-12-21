using Domain.Structure;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Structure;

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.Property(department => department.HeadName).HasMaxLength(ColumnLengths.Name);

        builder.References<Department, Faculty>(department => department.FacultyId);
    }
}
