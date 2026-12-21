namespace Domain.Allocation;

public sealed record InvitationDraft(Guid StudentId, string Message, DateTime ExpiresAt);
