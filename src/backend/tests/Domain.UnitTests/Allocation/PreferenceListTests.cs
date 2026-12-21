using Domain.Allocation;
using Domain.Campaigns;

namespace Domain.UnitTests.Allocation;

public sealed class PreferenceListTests
{
    private const PreferenceItemStatus Queued = PreferenceItemStatus.Queued;
    private const PreferenceItemStatus Pending = PreferenceItemStatus.Pending;
    private const PreferenceItemStatus Accepted = PreferenceItemStatus.Accepted;
    private const PreferenceItemStatus Rejected = PreferenceItemStatus.Rejected;
    private const PreferenceItemStatus Withdrawn = PreferenceItemStatus.Withdrawn;
    private const PreferenceItemStatus Cancelled = PreferenceItemStatus.Cancelled;

    [Fact]
    public void Create_Should_CreateEmptyDraft()
    {
        var list = PreferenceList.Create(Guid.NewGuid(), Guid.NewGuid(), TestData.Now);

        list.Status.ShouldBe(PreferenceListStatus.Draft);
        list.Items.ShouldBeEmpty();
    }

    [Fact]
    public void SetItems_Should_RankInOrderAndKeepExistingItems()
    {
        PreferenceList list = TestData.DraftList(2);
        PreferenceItem first = list.ItemAt(1);
        PreferenceItem second = list.ItemAt(2);
        var added = Guid.NewGuid();

        list.SetItems([new(second.SupervisorId, "motivation", 0.9m), new(added, null)], 2, TestData.Now)
            .ShouldSucceed();

        list.Items.ShouldNotContain(first);
        list.ItemAt(1).ShouldBeSameAs(second);
        second.Motivation.ShouldBe("motivation");
        second.SemanticScore.ShouldBe(0.9m);
        list.ItemAt(2).SupervisorId.ShouldBe(added);
        list.Items.ShouldAllBe(item => item.Status == null);
    }

    [Fact]
    public void SetItems_Should_AllowEmptyDraft()
    {
        PreferenceList list = TestData.DraftList(1);

        list.SetItems([], 5, TestData.Now).ShouldSucceed();

        list.Items.ShouldBeEmpty();
    }

    [Fact]
    public void SetItems_Should_Fail_WhenLongerThanAllowed()
    {
        TestData.DraftList(1).SetItems([TestData.Preference(), TestData.Preference()], 1, TestData.Now)
            .ShouldFailWith(PreferenceErrors.TooManyItems);
    }

    [Fact]
    public void SetItems_Should_Fail_WhenSupervisorRepeats()
    {
        PreferenceDraft draft = TestData.Preference();

        TestData.DraftList(1).SetItems([draft, draft], 5, TestData.Now)
            .ShouldFailWith(PreferenceErrors.DuplicateSupervisor);
    }

    [Fact]
    public void SetItems_Should_KeepSubmittedListSubmittedAndRestartCascade()
    {
        PreferenceList list = TestData.SubmittedList(2);
        PreferenceItem first = list.ItemAt(1);
        PreferenceItem second = list.ItemAt(2);
        list.ClearDomainEvents();

        list.SetItems([new(second.SupervisorId, null), new(first.SupervisorId, null)], 5, TestData.Now)
            .ShouldSucceed();

        list.Status.ShouldBe(PreferenceListStatus.Submitted);
        Statuses(list).ShouldBe([Pending, Queued]);
        second.Status.ShouldBe(Pending);
        list.DomainEvents.ShouldBe([new ApplicationReceivedDomainEvent(second.Id)]);
    }

    [Fact]
    public void SetItems_Should_NotAnnouncePendingApplicationAgain()
    {
        PreferenceList list = TestData.SubmittedList(1);
        list.ClearDomainEvents();

        list.SetItems([new(list.ItemAt(1).SupervisorId, "edited"), TestData.Preference()], 5, TestData.Now)
            .ShouldSucceed();

        Statuses(list).ShouldBe([Pending, Queued]);
        list.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void SetItems_Should_PromoteNext_WhenPendingChoiceIsRemoved()
    {
        PreferenceList list = TestData.SubmittedList(2);
        PreferenceItem second = list.ItemAt(2);
        list.ClearDomainEvents();

        list.SetItems([new(second.SupervisorId, null)], 5, TestData.Now).ShouldSucceed();

        list.Items.ShouldBe([second]);
        second.Rank.ShouldBe(1);
        second.Status.ShouldBe(Pending);
        list.DomainEvents.ShouldBe([new ApplicationReceivedDomainEvent(second.Id)]);
    }

    [Fact]
    public void SetItems_Should_KeepWithdrawnApplicationWithdrawn()
    {
        PreferenceList list = TestData.SubmittedList(2);
        PreferenceItem first = list.ItemAt(1);
        PreferenceItem second = list.ItemAt(2);
        list.WithdrawItem(first.Id, TestData.Now).ShouldSucceed();
        list.ClearDomainEvents();

        list.SetItems([new(first.SupervisorId, null), new(second.SupervisorId, "edited")], 5, TestData.Now)
            .ShouldSucceed();

        Statuses(list).ShouldBe([Withdrawn, Pending]);
        list.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void SetItems_Should_SendOnlyNewApplication_WhenAllOthersAreWithdrawn()
    {
        PreferenceList list = TestData.SubmittedList(1);
        Guid withdrawn = list.ItemAt(1).SupervisorId;
        list.WithdrawItem(list.ItemAt(1).Id, TestData.Now).ShouldSucceed();

        list.SetItems([new(withdrawn, "edited")], 5, TestData.Now).ShouldSucceed();
        Statuses(list).ShouldBe([Withdrawn]);

        list.SetItems([new(withdrawn, null), TestData.Preference()], 5, TestData.Now).ShouldSucceed();
        Statuses(list).ShouldBe([Withdrawn, Pending]);
        list.DomainEvents.ShouldContain(new ApplicationReceivedDomainEvent(list.ItemAt(2).Id));
    }

    [Fact]
    public void SetItems_Should_Fail_WhenSubmittedListBecomesEmpty()
    {
        TestData.SubmittedList(1).SetItems([], 5, TestData.Now).ShouldFailWith(PreferenceErrors.Empty);
    }

    [Fact]
    public void SetItems_Should_Fail_AfterDecision()
    {
        PreferenceList list = TestData.SubmittedList(2);
        list.RejectItem(list.ItemAt(1).Id, null, TestData.Now).ShouldSucceed();

        list.SetItems([TestData.Preference()], 5, TestData.Now).ShouldFailWith(PreferenceErrors.AlreadyReviewed);
    }

    [Fact]
    public void SetItems_Should_Fail_WhenLocked()
    {
        LockedList().SetItems([TestData.Preference()], 5, TestData.Now).ShouldFailWith(PreferenceErrors.Locked);
    }

    [Fact]
    public void Submit_Should_MakeFirstItemPendingAndQueueTheRest()
    {
        PreferenceList list = TestData.DraftList(3);

        list.Submit(TestData.Now).ShouldSucceed();

        list.Status.ShouldBe(PreferenceListStatus.Submitted);
        list.SubmittedAt.ShouldBe(TestData.Now);
        Statuses(list).ShouldBe([Pending, Queued, Queued]);
        list.DomainEvents.ShouldBe(
        [
            new PreferenceListSubmittedDomainEvent(list.Id),
            new ApplicationReceivedDomainEvent(list.ItemAt(1).Id)
        ]);
    }

    [Fact]
    public void Submit_Should_Fail_WhenEmptyOrNotDraft()
    {
        PreferenceList.Create(Guid.NewGuid(), Guid.NewGuid(), TestData.Now).Submit(TestData.Now)
            .ShouldFailWith(PreferenceErrors.Empty);
        TestData.SubmittedList(1).Submit(TestData.Now).ShouldFailWith(PreferenceErrors.NotDraft);
        LockedList().Submit(TestData.Now).ShouldFailWith(PreferenceErrors.NotDraft);
    }

    [Fact]
    public void Withdraw_Should_ReturnListToDraft()
    {
        PreferenceList list = TestData.SubmittedList(2);
        list.RejectItem(list.ItemAt(1).Id, "comment", TestData.Now).ShouldSucceed();

        list.Withdraw(TestData.Now).ShouldSucceed();

        list.Status.ShouldBe(PreferenceListStatus.Draft);
        list.SubmittedAt.ShouldBeNull();
        list.Items.ShouldAllBe(item => item.Status == null && item.DecidedAt == null && item.DecisionComment == null);
        list.DomainEvents.ShouldContain(new PreferenceListWithdrawnDomainEvent(list.Id));
        list.SetItems([TestData.Preference()], 5, TestData.Now).ShouldSucceed();
    }

    [Fact]
    public void Withdraw_Should_Fail_WhenNotSubmitted()
    {
        TestData.DraftList(1).Withdraw(TestData.Now).ShouldFailWith(PreferenceErrors.NotSubmitted);
        LockedList().Withdraw(TestData.Now).ShouldFailWith(PreferenceErrors.NotSubmitted);
    }

    [Fact]
    public void RejectItem_Should_PassTurnToNextChoiceUntilTheListEnds()
    {
        PreferenceList list = TestData.SubmittedList(3);
        PreferenceItem first = list.ItemAt(1);
        PreferenceItem second = list.ItemAt(2);

        list.RejectItem(first.Id, "Немає місць", TestData.Now).ShouldSucceed();

        Statuses(list).ShouldBe([Rejected, Pending, Queued]);
        first.DecidedAt.ShouldBe(TestData.Now);
        first.DecisionComment.ShouldBe("Немає місць");
        list.DomainEvents.ShouldContain(new ApplicationRejectedDomainEvent(first.Id));
        list.DomainEvents.ShouldContain(new ApplicationReceivedDomainEvent(second.Id));

        list.RejectItem(second.Id, null, TestData.Now).ShouldSucceed();
        Statuses(list).ShouldBe([Rejected, Rejected, Pending]);

        list.RejectItem(list.ItemAt(3).Id, null, TestData.Now).ShouldSucceed();
        Statuses(list).ShouldBe([Rejected, Rejected, Rejected]);
        list.Status.ShouldBe(PreferenceListStatus.Submitted);
    }

    [Fact]
    public void AcceptItem_Should_AssignStudentAndCancelTheRest()
    {
        PreferenceList list = TestData.SubmittedList(3);
        list.RejectItem(list.ItemAt(1).Id, null, TestData.Now).ShouldSucceed();
        PreferenceItem second = list.ItemAt(2);
        SupervisorQuota quota = list.QuotaAt(2);

        Assignment assignment = list.AcceptItem(second.Id, quota, studentAssigned: false, TestData.Now).Get();

        Statuses(list).ShouldBe([Rejected, Accepted, Cancelled]);
        second.DecidedAt.ShouldBe(TestData.Now);
        list.Status.ShouldBe(PreferenceListStatus.Locked);
        list.DomainEvents.ShouldContain(new ApplicationAcceptedDomainEvent(second.Id));
        quota.FilledSlots.ShouldBe(1);
        assignment.ShouldSatisfyAllConditions(
            () => assignment.Source.ShouldBe(AssignmentSource.Application),
            () => assignment.StudentId.ShouldBe(list.StudentId),
            () => assignment.CampaignId.ShouldBe(list.CampaignId),
            () => assignment.SupervisorId.ShouldBe(second.SupervisorId),
            () => assignment.PreferenceItemId.ShouldBe(second.Id),
            () => assignment.MatchedPreferenceRank.ShouldBe(2));
    }

    [Fact]
    public void AcceptItem_Should_ChangeNothing_WhenThereIsNoFreeSlot()
    {
        PreferenceList list = TestData.SubmittedList(2);

        list.AcceptItem(list.ItemAt(1).Id, list.QuotaAt(1, slots: 0), studentAssigned: false, TestData.Now)
            .ShouldFailWith(QuotaErrors.NoFreeSlots);

        Statuses(list).ShouldBe([Pending, Queued]);
        list.Status.ShouldBe(PreferenceListStatus.Submitted);
    }

    [Fact]
    public void AcceptItem_Should_Fail_WhenQuotaBelongsToAnotherSupervisorOrCampaign()
    {
        PreferenceList list = TestData.SubmittedList(2);
        Guid itemId = list.ItemAt(1).Id;
        SupervisorQuota otherSupervisor = list.QuotaAt(2);
        var otherCampaign =
            SupervisorQuota.Create(Guid.NewGuid(), list.ItemAt(1).SupervisorId, 1, TestData.Now);

        list.AcceptItem(itemId, otherSupervisor, studentAssigned: false, TestData.Now)
            .ShouldFailWith(QuotaErrors.WrongQuota);
        list.AcceptItem(itemId, otherCampaign, studentAssigned: false, TestData.Now)
            .ShouldFailWith(QuotaErrors.WrongQuota);

        Statuses(list).ShouldBe([Pending, Queued]);
        otherSupervisor.FilledSlots.ShouldBe(0);
        otherCampaign.FilledSlots.ShouldBe(0);
    }

    [Fact]
    public void AcceptItem_Should_Fail_WhenStudentIsAssigned()
    {
        PreferenceList list = TestData.SubmittedList(1);
        SupervisorQuota quota = list.QuotaAt(1);

        list.AcceptItem(list.ItemAt(1).Id, quota, studentAssigned: true, TestData.Now)
            .ShouldFailWith(AssignmentErrors.StudentAlreadyAssigned);

        quota.FreeSlots().ShouldBe(1);
    }

    [Fact]
    public void Decision_Should_Fail_WhenItemIsNotPending()
    {
        PreferenceList list = TestData.SubmittedList(2);
        SupervisorQuota quota = list.QuotaAt(2);
        Guid queued = list.ItemAt(2).Id;
        PreferenceList draft = TestData.DraftList(1);

        list.AcceptItem(queued, quota, studentAssigned: false, TestData.Now)
            .ShouldFailWith(PreferenceErrors.ApplicationNotPending);
        list.RejectItem(queued, null, TestData.Now).ShouldFailWith(PreferenceErrors.ApplicationNotPending);
        draft.RejectItem(draft.ItemAt(1).Id, null, TestData.Now)
            .ShouldFailWith(PreferenceErrors.ApplicationNotPending);
        quota.FreeSlots().ShouldBe(1);
    }

    [Fact]
    public void ItemActions_Should_Fail_WhenItemIsNotInTheList()
    {
        PreferenceList list = TestData.SubmittedList(1);
        var id = Guid.NewGuid();
        Error error = PreferenceErrors.ApplicationNotFound(id);

        list.AcceptItem(id, TestData.Quota(), studentAssigned: false, TestData.Now).ShouldFailWith(error);
        list.RejectItem(id, null, TestData.Now).ShouldFailWith(error);
        list.WithdrawItem(id, TestData.Now).ShouldFailWith(error);
    }

    [Fact]
    public void WithdrawItem_Should_PromoteNext_WhenItWasPending()
    {
        PreferenceList list = TestData.SubmittedList(2);

        list.WithdrawItem(list.ItemAt(1).Id, TestData.Now).ShouldSucceed();

        Statuses(list).ShouldBe([Withdrawn, Pending]);
        list.DomainEvents.ShouldContain(new ApplicationReceivedDomainEvent(list.ItemAt(2).Id));
    }

    [Fact]
    public void WithdrawItem_Should_KeepPendingItem_WhenItWasQueued()
    {
        PreferenceList list = TestData.SubmittedList(3);

        list.WithdrawItem(list.ItemAt(2).Id, TestData.Now).ShouldSucceed();
        Statuses(list).ShouldBe([Pending, Withdrawn, Queued]);

        list.RejectItem(list.ItemAt(1).Id, null, TestData.Now).ShouldSucceed();
        Statuses(list).ShouldBe([Rejected, Withdrawn, Pending]);
    }

    [Fact]
    public void WithdrawItem_Should_Fail_WhenItemIsNotSentOrDecided()
    {
        PreferenceList draft = TestData.DraftList(1);
        PreferenceList locked = LockedList();

        draft.WithdrawItem(draft.ItemAt(1).Id, TestData.Now).ShouldFailWith(PreferenceErrors.ApplicationNotPending);
        locked.WithdrawItem(locked.ItemAt(1).Id, TestData.Now)
            .ShouldFailWith(PreferenceErrors.ApplicationNotPending);
    }

    private static PreferenceList LockedList()
    {
        PreferenceList list = TestData.SubmittedList(1);
        list.AcceptItem(list.ItemAt(1).Id, list.QuotaAt(1), studentAssigned: false, TestData.Now).Get();

        return list;
    }

    private static IEnumerable<PreferenceItemStatus?> Statuses(PreferenceList list) =>
        list.Items.OrderBy(item => item.Rank).Select(item => item.Status);
}
