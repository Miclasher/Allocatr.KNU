using Domain.Structure;
using Domain.Users;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Users;

internal sealed class StudentProfileConfiguration : IEntityTypeConfiguration<StudentProfile>
{
    public void Configure(EntityTypeBuilder<StudentProfile> builder)
    {
        builder.Property(student => student.StudentCardNumber).HasMaxLength(ColumnLengths.Code);
        builder.Property(student => student.Gpa).HasPrecision(5, 2);

        builder.HasIndex(student => student.StudentCardNumber).IsUnique();

        builder.References<StudentProfile, StudentGroup>(student => student.GroupId);
        builder.References<StudentProfile, AdminProfile>(student => student.GpaUpdatedById);
    }
}
