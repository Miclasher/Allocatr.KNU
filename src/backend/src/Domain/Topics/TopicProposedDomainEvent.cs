using SharedKernel;

namespace Domain.Topics;

public sealed record TopicProposedDomainEvent(Guid TopicId) : IDomainEvent;
