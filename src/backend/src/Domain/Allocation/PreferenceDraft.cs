namespace Domain.Allocation;

public sealed record PreferenceDraft(Guid SupervisorId, string? Motivation, decimal? SemanticScore = null);
