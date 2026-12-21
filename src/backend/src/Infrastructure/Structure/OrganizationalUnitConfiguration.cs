using Domain.Structure;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Structure;

internal sealed class OrganizationalUnitConfiguration : IEntityTypeConfiguration<OrganizationalUnit>
{
    public void Configure(EntityTypeBuilder<OrganizationalUnit> builder)
    {
        builder.ToTable("organizational_units", Schemas.Structure);
        builder.HasKey(unit => unit.Id);

        builder.HasDiscriminator<string>("Kind")
            .HasValue<Faculty>("Faculty")
            .HasValue<Department>("Department");
        builder.Property("Kind").HasMaxLength(ColumnLengths.Enum);

        builder.Property(unit => unit.Code).HasMaxLength(ColumnLengths.Code);
        builder.Property(unit => unit.NameUa).HasMaxLength(ColumnLengths.Name);
        builder.Property(unit => unit.NameEn).HasMaxLength(ColumnLengths.Name);
        builder.Property(unit => unit.ShortName).HasMaxLength(ColumnLengths.Name);

        builder.HasIndex(unit => unit.Code).IsUnique();
    }
}
