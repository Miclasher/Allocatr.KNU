using SharedKernel;

namespace Domain.Topics;

public sealed record TopicApprovedDomainEvent(Guid TopicId) : IDomainEvent;
