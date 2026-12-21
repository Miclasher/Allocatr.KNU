using Domain.Topics;
using SharedKernel;

namespace Domain.Documents;

public sealed class GeneratedDocument : Entity<Guid>
{
    private GeneratedDocument(
        DocumentTemplate template,
        TopicProposal topic,
        FileFormat format,
        string fileLocation,
        string checksum,
        DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        AssignmentId = topic.AssignmentId;
        TopicId = topic.Id;
        TemplateId = template.Id;
        Type = template.Type;
        Format = format;
        FileUri = fileLocation;
        Checksum = checksum;
        GeneratedAt = utcNow;
        SignatureStatus = SignatureStatus.NotSigned;
    }

    // For EF Core
    private GeneratedDocument()
    {
    }

    public Guid AssignmentId { get; private set; }
    public Guid TopicId { get; private set; }
    public Guid TemplateId { get; private set; }
    public DocumentType Type { get; private set; }
    public FileFormat Format { get; private set; }
    public string FileUri { get; private set; }
    public string Checksum { get; private set; }
    public DateTime GeneratedAt { get; private set; }
    public SignatureStatus SignatureStatus { get; private set; }

    public static Result<GeneratedDocument> Create(
        DocumentTemplate template,
        TopicProposal topic,
        FileFormat format,
        string fileLocation,
        string checksum,
        DateTime utcNow)
    {
        if (topic.Status != TopicStatus.Approved)
        {
            return DocumentErrors.TopicNotApproved;
        }

        var document = new GeneratedDocument(template, topic, format, fileLocation, checksum, utcNow);
        document.Raise(new DocumentGeneratedDomainEvent(document.Id));

        return document;
    }
}
