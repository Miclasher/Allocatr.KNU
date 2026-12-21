using Domain.Allocation;
using SharedKernel;

namespace Domain.Topics;

/// <summary>One version of an assignment's topic. A new version is proposed after a revision request or a rejection.</summary>
public sealed class TopicProposal : Entity<Guid>
{
    private TopicProposal(Guid assignmentId, Guid proposedById, TopicContent content, int version, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        AssignmentId = assignmentId;
        ProposedById = proposedById;
        TitleUa = content.TitleUa;
        TitleEn = content.TitleEn;
        Annotation = content.Annotation;
        Version = version;
        Status = TopicStatus.Proposed;
        ProposedAt = utcNow;
    }

    // For EF Core
    private TopicProposal()
    {
    }

    public Guid AssignmentId { get; private set; }

    /// <summary>The <c>UserAccount</c> that proposed the topic.</summary>
    public Guid ProposedById { get; private set; }
    public string TitleUa { get; private set; }
    public string TitleEn { get; private set; }
    public string Annotation { get; private set; }
    public int Version { get; private set; }
    public TopicStatus Status { get; private set; }
    public DateTime ProposedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? ReviewComment { get; private set; }

    /// <param name="assignment">The assignment the topic belongs to.</param>
    /// <param name="previous">The latest version of the assignment's topic, if there is one.</param>
    /// <param name="proposedById">The user who proposes the topic.</param>
    /// <param name="content">The titles and the annotation.</param>
    /// <param name="utcNow">The current time.</param>
    public static Result<TopicProposal> Propose(
        Assignment assignment,
        TopicProposal? previous,
        Guid proposedById,
        TopicContent content,
        DateTime utcNow)
    {
        if (assignment.Status != AssignmentStatus.Active)
        {
            return AssignmentErrors.NotActive;
        }

        if (previous is not null && previous.AssignmentId != assignment.Id)
        {
            return TopicErrors.WrongPreviousVersion;
        }

        if (previous?.Status is TopicStatus.Proposed or TopicStatus.Approved)
        {
            return TopicErrors.NewVersionNotAllowed;
        }

        int version = (previous?.Version ?? 0) + 1;
        var topic = new TopicProposal(assignment.Id, proposedById, content, version, utcNow);
        topic.Raise(new TopicProposedDomainEvent(topic.Id));

        return topic;
    }

    public Result Approve(string? comment, DateTime utcNow) =>
        Review(TopicStatus.Approved, comment, new TopicApprovedDomainEvent(Id), utcNow);

    public Result RequestRevision(string comment, DateTime utcNow) =>
        Review(TopicStatus.RevisionRequested, comment, new TopicRevisionRequestedDomainEvent(Id), utcNow);

    public Result Reject(string comment, DateTime utcNow) =>
        Review(TopicStatus.Rejected, comment, new TopicRejectedDomainEvent(Id), utcNow);

    private Result Review(TopicStatus decision, string? comment, IDomainEvent domainEvent, DateTime utcNow)
    {
        if (Status != TopicStatus.Proposed)
        {
            return TopicErrors.NotUnderReview;
        }

        Status = decision;
        ReviewComment = comment;
        ReviewedAt = utcNow;
        Raise(domainEvent);

        return new Success();
    }
}
