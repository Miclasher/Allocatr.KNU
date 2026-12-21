using Domain.Allocation;
using Domain.Campaigns;
using Domain.Topics;
using Domain.Users;

namespace Domain.UnitTests.Topics;

public sealed class TopicProposalTests
{
    private static readonly TopicContent Content = new("Тема", "Topic", "Анотація");
    private readonly Assignment _assignment = TestData.Assignment();

    [Fact]
    public void Propose_Should_CreateFirstVersion()
    {
        TopicProposal topic = Propose(null).Get();

        topic.Version.ShouldBe(1);
        topic.Status.ShouldBe(TopicStatus.Proposed);
        topic.AssignmentId.ShouldBe(_assignment.Id);
        new TopicContent(topic.TitleUa, topic.TitleEn, topic.Annotation).ShouldBe(Content);
        topic.DomainEvents.ShouldBe([new TopicProposedDomainEvent(topic.Id)]);
    }

    [Fact]
    public void Propose_Should_IncrementVersion_AfterRevisionRequestOrRejection()
    {
        TopicProposal first = Propose(null).Get();
        first.RequestRevision("Уточніть", TestData.Now).ShouldSucceed();

        TopicProposal second = Propose(first).Get();
        second.Version.ShouldBe(2);

        second.Reject("Ні", TestData.Now).ShouldSucceed();
        Propose(second).Get().Version.ShouldBe(3);
    }

    [Fact]
    public void Propose_Should_Fail_WhenPreviousIsUnderReviewOrApproved()
    {
        TopicProposal previous = Propose(null).Get();
        Propose(previous).ShouldFailWith(TopicErrors.NewVersionNotAllowed);

        previous.Approve(null, TestData.Now).ShouldSucceed();
        Propose(previous).ShouldFailWith(TopicErrors.NewVersionNotAllowed);
    }

    [Fact]
    public void Propose_Should_Fail_WhenPreviousBelongsToAnotherAssignment()
    {
        TopicProposal previous = Propose(null).Get();
        previous.Reject("Ні", TestData.Now).ShouldSucceed();

        TopicProposal.Propose(TestData.Assignment(), previous, Guid.NewGuid(), Content, TestData.Now)
            .ShouldFailWith(TopicErrors.WrongPreviousVersion);
    }

    [Fact]
    public void Propose_Should_Fail_WhenAssignmentIsSuperseded()
    {
        AdminProfile admin = TestData.Admin(Permission.CorrectAllocation);
        var quota = SupervisorQuota.Create(Guid.NewGuid(), Guid.NewGuid(), 2, TestData.Now);
        var studentId = Guid.NewGuid();
        Assignment assignment = Assignment.CreateManual(studentId, quota, admin, "a", TestData.Now).Get();
        Assignment replacement = Assignment.CreateManual(studentId, quota, admin, "b", TestData.Now).Get();
        assignment.Supersede(replacement, quota).ShouldSucceed();

        TopicProposal.Propose(assignment, null, Guid.NewGuid(), Content, TestData.Now)
            .ShouldFailWith(AssignmentErrors.NotActive);
    }

    [Fact]
    public void Review_Should_RecordDecision()
    {
        TopicProposal approved = Propose(null).Get();
        TopicProposal revised = Propose(null).Get();
        TopicProposal rejected = Propose(null).Get();

        approved.Approve("Добре", TestData.Now).ShouldSucceed();
        revised.RequestRevision("Уточніть", TestData.Now).ShouldSucceed();
        rejected.Reject("Ні", TestData.Now).ShouldSucceed();

        (approved.Status, approved.ReviewComment).ShouldBe((TopicStatus.Approved, "Добре"));
        (revised.Status, revised.ReviewComment).ShouldBe((TopicStatus.RevisionRequested, "Уточніть"));
        (rejected.Status, rejected.ReviewComment).ShouldBe((TopicStatus.Rejected, "Ні"));
        approved.ReviewedAt.ShouldBe(TestData.Now);
        approved.DomainEvents.ShouldContain(new TopicApprovedDomainEvent(approved.Id));
        revised.DomainEvents.ShouldContain(new TopicRevisionRequestedDomainEvent(revised.Id));
        rejected.DomainEvents.ShouldContain(new TopicRejectedDomainEvent(rejected.Id));
    }

    [Fact]
    public void Review_Should_Fail_WhenAlreadyReviewed()
    {
        TopicProposal topic = Propose(null).Get();
        topic.Approve(null, TestData.Now).ShouldSucceed();

        topic.Approve(null, TestData.Now).ShouldFailWith(TopicErrors.NotUnderReview);
        topic.RequestRevision("c", TestData.Now).ShouldFailWith(TopicErrors.NotUnderReview);
        topic.Reject("c", TestData.Now).ShouldFailWith(TopicErrors.NotUnderReview);
    }

    private Result<TopicProposal> Propose(TopicProposal? previous) =>
        TopicProposal.Propose(_assignment, previous, Guid.NewGuid(), Content, TestData.Now);
}
