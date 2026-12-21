using Domain.Documents;
using Domain.Structure;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Documents;

internal sealed class DocumentTemplateConfiguration : IEntityTypeConfiguration<DocumentTemplate>
{
    public void Configure(EntityTypeBuilder<DocumentTemplate> builder)
    {
        builder.ToTable("document_templates", Schemas.Documents);
        builder.HasKey(template => template.Id);

        builder.Property(template => template.Name).HasMaxLength(ColumnLengths.Name);

        builder.HasIndex(template => new { template.UnitId, template.Type, template.Version }).IsUnique();

        builder.References<DocumentTemplate, OrganizationalUnit>(template => template.UnitId);
    }
}
