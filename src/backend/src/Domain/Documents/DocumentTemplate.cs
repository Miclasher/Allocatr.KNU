using SharedKernel;

namespace Domain.Documents;

public sealed class DocumentTemplate : Entity<Guid>
{
    private DocumentTemplate(Guid unitId, DocumentType type, string name, int version, string body)
        : base(Guid.CreateVersion7())
    {
        UnitId = unitId;
        Type = type;
        Name = name;
        Version = version;
        Body = body;
        IsActive = true;
    }

    // For EF Core
    private DocumentTemplate()
    {
    }

    /// <summary>The faculty or department that owns the template.</summary>
    public Guid UnitId { get; private set; }
    public DocumentType Type { get; private set; }
    public string Name { get; private set; }
    public int Version { get; private set; }
    public string Body { get; private set; }
    public bool IsActive { get; private set; }

    public static DocumentTemplate Create(Guid unitId, DocumentType type, string name, int version, string body) =>
        new(unitId, type, name, version, body);
}
