using SharedKernel;

namespace Domain.Allocation;

public sealed record InvitationSentDomainEvent(Guid InvitationId) : IDomainEvent;
