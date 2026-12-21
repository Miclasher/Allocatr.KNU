using SharedKernel;

namespace Domain.Allocation;

public sealed record AssignmentCreatedDomainEvent(Guid AssignmentId) : IDomainEvent;
