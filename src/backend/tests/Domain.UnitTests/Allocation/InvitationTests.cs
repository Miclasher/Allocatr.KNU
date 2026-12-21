using Domain.Allocation;
using Domain.Campaigns;
using Domain.Users;

namespace Domain.UnitTests.Allocation;

public sealed class InvitationTests
{
    private static readonly DateTime ExpiresAt = TestData.Now.AddDays(3);

    [Fact]
    public void Send_Should_CreatePendingInvitation()
    {
        AllocationCampaign campaign = Campaign();
        SupervisorProfile supervisor = TestData.Supervisor();

        Invitation invitation = Send(campaign, supervisor).Get();

        invitation.CampaignId.ShouldBe(campaign.Id);
        invitation.SupervisorId.ShouldBe(supervisor.Id);
        invitation.Status.ShouldBe(InvitationStatus.Pending);
        invitation.SentAt.ShouldBe(TestData.Now);
        invitation.DomainEvents.ShouldBe([new InvitationSentDomainEvent(invitation.Id)]);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    public void Send_Should_RespectInviteLimit(int usedInvitations, bool limitReached)
    {
        Result<Invitation> result = Send(Campaign(), TestData.Supervisor(), usedInvitations: usedInvitations);

        if (limitReached)
        {
            result.ShouldFailWith(InvitationErrors.LimitReached);
        }
        else
        {
            result.Get();
        }
    }

    [Fact]
    public void Send_Should_Fail_WhenInvitationStageIsNotOpen()
    {
        Send(TestData.ActiveCampaign(3, StageType.QuotaSetup, StageType.DirectInvites), TestData.Supervisor())
            .ShouldFailWith(CampaignErrors.StageClosed);
    }

    [Fact]
    public void Send_Should_Fail_WhenSupervisorIsNotVerified()
    {
        Send(Campaign(), TestData.Supervisor(verified: false)).ShouldFailWith(ProfileErrors.NotVerified);
    }

    [Fact]
    public void Send_Should_Fail_WhenStudentIsAssigned()
    {
        Send(Campaign(), TestData.Supervisor(), studentAssigned: true)
            .ShouldFailWith(InvitationErrors.StudentAlreadyAssigned);
    }

    [Fact]
    public void Send_Should_Fail_WhenExpiryIsNotWithinStage()
    {
        Send(Campaign(), TestData.Supervisor(), expiresAt: TestData.Now)
            .ShouldFailWith(InvitationErrors.InvalidExpiry);
        Send(Campaign(), TestData.Supervisor(), expiresAt: TestData.StageEnd.AddTicks(1))
            .ShouldFailWith(InvitationErrors.InvalidExpiry);
        Send(Campaign(), TestData.Supervisor(), expiresAt: TestData.StageEnd).Get();
    }

    [Fact]
    public void Accept_Should_AssignStudentAndLockPreferences()
    {
        Invitation invitation = Pending();
        SupervisorQuota quota = TestData.QuotaFor(invitation);
        PreferenceList preferences = PreferencesOf(invitation, 2);
        preferences.Submit(TestData.Now).ShouldSucceed();

        Assignment assignment = invitation.Accept(quota, preferences, studentAssigned: false, TestData.Now).Get();

        invitation.Status.ShouldBe(InvitationStatus.Accepted);
        invitation.RespondedAt.ShouldBe(TestData.Now);
        invitation.DomainEvents.ShouldContain(new InvitationAcceptedDomainEvent(invitation.Id));
        quota.FreeSlots().ShouldBe(0);
        preferences.Status.ShouldBe(PreferenceListStatus.Locked);
        preferences.Items.ShouldAllBe(item => item.Status == PreferenceItemStatus.Cancelled);
        assignment.ShouldSatisfyAllConditions(
            () => assignment.Source.ShouldBe(AssignmentSource.Invitation),
            () => assignment.Status.ShouldBe(AssignmentStatus.Active),
            () => assignment.InvitationId.ShouldBe(invitation.Id),
            () => assignment.StudentId.ShouldBe(invitation.StudentId),
            () => assignment.SupervisorId.ShouldBe(invitation.SupervisorId),
            () => assignment.MatchedPreferenceRank.ShouldBeNull(),
            () => assignment.DomainEvents.ShouldBe([new AssignmentCreatedDomainEvent(assignment.Id)]));
    }

    [Fact]
    public void Accept_Should_LockDraftPreferences()
    {
        Invitation invitation = Pending();
        PreferenceList preferences = PreferencesOf(invitation, 1);

        invitation.Accept(TestData.QuotaFor(invitation), preferences, studentAssigned: false, TestData.Now).Get();

        preferences.Status.ShouldBe(PreferenceListStatus.Locked);
        preferences.ItemAt(1).Status.ShouldBe(PreferenceItemStatus.Cancelled);
    }

    [Fact]
    public void Accept_Should_Succeed_WhenThereIsNoPreferenceList()
    {
        Invitation invitation = Pending();

        invitation.Accept(TestData.QuotaFor(invitation), null, studentAssigned: false, TestData.Now).Get();
    }

    [Fact]
    public void Accept_Should_ChangeNothing_WhenThereIsNoFreeSlot()
    {
        Invitation invitation = Pending();
        PreferenceList preferences = PreferencesOf(invitation, 1);

        invitation.Accept(TestData.QuotaFor(invitation, slots: 0), preferences, studentAssigned: false, TestData.Now)
            .ShouldFailWith(QuotaErrors.NoFreeSlots);

        invitation.Status.ShouldBe(InvitationStatus.Pending);
        preferences.Status.ShouldBe(PreferenceListStatus.Draft);
    }

    [Fact]
    public void Accept_Should_Fail_WhenQuotaBelongsToAnotherSupervisorOrCampaign()
    {
        Invitation invitation = Pending();
        var otherSupervisor = SupervisorQuota.Create(invitation.CampaignId, Guid.NewGuid(), 1, TestData.Now);
        var otherCampaign = SupervisorQuota.Create(Guid.NewGuid(), invitation.SupervisorId, 1, TestData.Now);

        invitation.Accept(otherSupervisor, null, studentAssigned: false, TestData.Now)
            .ShouldFailWith(QuotaErrors.WrongQuota);
        invitation.Accept(otherCampaign, null, studentAssigned: false, TestData.Now)
            .ShouldFailWith(QuotaErrors.WrongQuota);

        invitation.Status.ShouldBe(InvitationStatus.Pending);
        otherSupervisor.FilledSlots.ShouldBe(0);
    }

    [Fact]
    public void Accept_Should_Fail_WhenPreferencesBelongToAnotherStudentOrCampaign()
    {
        Invitation invitation = Pending();
        SupervisorQuota quota = TestData.QuotaFor(invitation);
        var otherStudent = PreferenceList.Create(invitation.CampaignId, Guid.NewGuid(), TestData.Now);
        var otherCampaign = PreferenceList.Create(Guid.NewGuid(), invitation.StudentId, TestData.Now);

        invitation.Accept(quota, otherStudent, studentAssigned: false, TestData.Now)
            .ShouldFailWith(PreferenceErrors.WrongList);
        invitation.Accept(quota, otherCampaign, studentAssigned: false, TestData.Now)
            .ShouldFailWith(PreferenceErrors.WrongList);

        otherStudent.Status.ShouldBe(PreferenceListStatus.Draft);
        quota.FreeSlots().ShouldBe(1);
    }

    [Fact]
    public void Accept_Should_Fail_WhenStudentIsAssigned()
    {
        Invitation invitation = Pending();
        SupervisorQuota quota = TestData.QuotaFor(invitation);

        invitation.Accept(quota, null, studentAssigned: true, TestData.Now)
            .ShouldFailWith(InvitationErrors.StudentAlreadyAssigned);

        quota.FreeSlots().ShouldBe(1);
    }

    [Fact]
    public void Decline_Should_KeepReason()
    {
        Invitation invitation = Pending();

        invitation.Decline("Інша тема", TestData.Now).ShouldSucceed();

        invitation.Status.ShouldBe(InvitationStatus.Declined);
        invitation.DeclineReason.ShouldBe("Інша тема");
        invitation.RespondedAt.ShouldBe(TestData.Now);
        invitation.DomainEvents.ShouldContain(new InvitationDeclinedDomainEvent(invitation.Id));
    }

    [Fact]
    public void Revoke_Should_RevokePendingInvitation()
    {
        Invitation invitation = Pending();

        invitation.Revoke(TestData.Now).ShouldSucceed();

        invitation.Status.ShouldBe(InvitationStatus.Revoked);
        invitation.DomainEvents.ShouldContain(new InvitationRevokedDomainEvent(invitation.Id));
    }

    [Fact]
    public void AnsweredInvitation_Should_NotChangeAgain()
    {
        Invitation invitation = Pending();
        invitation.Decline(null, TestData.Now).ShouldSucceed();

        invitation.Accept(TestData.QuotaFor(invitation), null, studentAssigned: false, TestData.Now)
            .ShouldFailWith(InvitationErrors.NotPending);
        invitation.Decline(null, TestData.Now).ShouldFailWith(InvitationErrors.NotPending);
        invitation.Revoke(TestData.Now).ShouldFailWith(InvitationErrors.NotPending);
        invitation.StatusAt(ExpiresAt).ShouldBe(InvitationStatus.Declined);
    }

    [Fact]
    public void ExpiredInvitation_Should_NotChange()
    {
        Invitation invitation = Pending();

        invitation.StatusAt(ExpiresAt.AddTicks(-1)).ShouldBe(InvitationStatus.Pending);
        invitation.StatusAt(ExpiresAt).ShouldBe(InvitationStatus.Expired);
        invitation.Accept(TestData.QuotaFor(invitation), null, studentAssigned: false, ExpiresAt)
            .ShouldFailWith(InvitationErrors.Expired);
        invitation.Decline(null, ExpiresAt).ShouldFailWith(InvitationErrors.Expired);
        invitation.Revoke(ExpiresAt).ShouldFailWith(InvitationErrors.Expired);
    }

    private static AllocationCampaign Campaign() =>
        TestData.ActiveCampaign(inviteLimit: 3, StageType.DirectInvites);

    /// <summary>A draft list of the invited student.</summary>
    private static PreferenceList PreferencesOf(Invitation invitation, int items)
    {
        var list = PreferenceList.Create(invitation.CampaignId, invitation.StudentId, TestData.Now);
        list.SetItems([.. Enumerable.Range(1, items).Select(_ => TestData.Preference())], items, TestData.Now)
            .ShouldSucceed();

        return list;
    }

    private static Invitation Pending() => Send(Campaign(), TestData.Supervisor()).Get();

    private static Result<Invitation> Send(
        AllocationCampaign campaign,
        SupervisorProfile supervisor,
        int usedInvitations = 0,
        bool studentAssigned = false,
        DateTime? expiresAt = null) =>
        Invitation.Send(
            campaign,
            supervisor,
            new InvitationDraft(Guid.NewGuid(), "Запрошую", expiresAt ?? ExpiresAt),
            usedInvitations,
            studentAssigned,
            TestData.Now);
}
