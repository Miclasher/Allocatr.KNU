using Domain.Allocation;
using Domain.Documents;
using Domain.Topics;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Documents;

internal sealed class GeneratedDocumentConfiguration : IEntityTypeConfiguration<GeneratedDocument>
{
    public void Configure(EntityTypeBuilder<GeneratedDocument> builder)
    {
        builder.ToTable("generated_documents", Schemas.Documents);
        builder.HasKey(document => document.Id);

        builder.Property(document => document.FileUri).HasMaxLength(ColumnLengths.Link);
        builder.Property(document => document.Checksum).HasMaxLength(ColumnLengths.Name);
        builder.HasRowVersion();

        builder.References<GeneratedDocument, Assignment>(document => document.AssignmentId);
        builder.References<GeneratedDocument, TopicProposal>(document => document.TopicId);
        builder.References<GeneratedDocument, DocumentTemplate>(document => document.TemplateId);
    }
}
