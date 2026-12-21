using Domain.Structure;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Structure;

internal sealed class EducationalProgramConfiguration : IEntityTypeConfiguration<EducationalProgram>
{
    public void Configure(EntityTypeBuilder<EducationalProgram> builder)
    {
        builder.ToTable("educational_programs", Schemas.Structure);
        builder.HasKey(program => program.Id);

        builder.Property(program => program.Code).HasMaxLength(ColumnLengths.Code);
        builder.Property(program => program.Name).HasMaxLength(ColumnLengths.Name);
        builder.Property(program => program.SpecialtyCode).HasMaxLength(ColumnLengths.Code);

        builder.HasIndex(program => program.Code).IsUnique();

        builder.References<EducationalProgram, Faculty>(program => program.FacultyId);
        builder.HasLinks(program => program.Departments, "educational_program_departments", Schemas.Structure);
    }
}
