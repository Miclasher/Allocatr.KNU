using SharedKernel;

namespace Domain.Allocation;

public sealed record InvitationRevokedDomainEvent(Guid InvitationId) : IDomainEvent;
