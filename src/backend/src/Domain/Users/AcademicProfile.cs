using Domain.Research;

namespace Domain.Users;

public abstract class AcademicProfile : Profile
{
    private readonly List<ResearchInterest> _interests = [];

    protected AcademicProfile(Guid userId, RoleType role, DateTime utcNow)
        : base(userId, role, utcNow)
    {
        ContactLinks = [];
    }

    // For EF Core
    protected AcademicProfile()
    {
    }

    public string? Bio { get; private set; }
    public string? ResearchStatement { get; private set; }
    public string[] ContactLinks { get; private set; }

    /// <summary>Placeholder: becomes a pgvector column in BE-21.</summary>
    public float[]? Embedding { get; private set; }
    public DateTime? EmbeddingUpdatedAt { get; private set; }
    public IReadOnlyCollection<ResearchInterest> Interests => _interests.AsReadOnly();

    public void UpdateDetails(string? bio, string? researchStatement, IReadOnlyCollection<string> contactLinks)
    {
        Bio = bio;
        ResearchStatement = researchStatement;
        ContactLinks = [.. contactLinks];
        Raise(new ProfileChangedDomainEvent(Id));
    }

    public void SetInterests(IReadOnlyCollection<ResearchInterest> interests)
    {
        ResearchInterest[] distinct = [.. interests.DistinctBy(interest => interest.Id)];

        _interests.Clear();
        _interests.AddRange(distinct);
        Raise(new ProfileChangedDomainEvent(Id));
    }

    public void SetEmbedding(float[] embedding, DateTime utcNow)
    {
        Embedding = embedding;
        EmbeddingUpdatedAt = utcNow;
    }
}
