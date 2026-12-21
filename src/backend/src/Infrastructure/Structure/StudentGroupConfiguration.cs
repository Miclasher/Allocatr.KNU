using Domain.Structure;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Structure;

internal sealed class StudentGroupConfiguration : IEntityTypeConfiguration<StudentGroup>
{
    public void Configure(EntityTypeBuilder<StudentGroup> builder)
    {
        builder.ToTable("student_groups", Schemas.Structure);
        builder.HasKey(group => group.Id);

        builder.Property(group => group.Code).HasMaxLength(ColumnLengths.Code);

        // Codes repeat from year to year, so they are unique only within an admission year.
        builder.HasIndex(group => new { group.Code, group.AdmissionYear }).IsUnique();

        builder.References<StudentGroup, EducationalProgram>(group => group.ProgramId);
        builder.References<StudentGroup, Department>(group => group.DepartmentId);
    }
}
