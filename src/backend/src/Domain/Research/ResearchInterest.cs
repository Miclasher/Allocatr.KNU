using SharedKernel;

namespace Domain.Research;

public sealed class ResearchInterest : Entity<Guid>
{
    private ResearchInterest(string label, string? description, Guid? parentId)
        : base(Guid.CreateVersion7())
    {
        Label = label;
        Description = description;
        ParentId = parentId;
    }

    // For EF Core
    private ResearchInterest()
    {
    }

    public string Label { get; private set; }
    public string? Description { get; private set; }
    public Guid? ParentId { get; private set; }

    /// <summary>Placeholder: becomes a pgvector column in BE-21.</summary>
    public float[]? Embedding { get; private set; }

    public static ResearchInterest Create(string label, string? description = null, Guid? parentId = null) =>
        new(label, description, parentId);

    public void SetEmbedding(float[] embedding) => Embedding = embedding;
}
