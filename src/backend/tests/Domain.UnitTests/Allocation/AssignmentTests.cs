using Domain.Allocation;
using Domain.Campaigns;
using Domain.Users;

namespace Domain.UnitTests.Allocation;

public sealed class AssignmentTests
{
    private readonly AdminProfile _admin = TestData.Admin(Permission.CorrectAllocation);

    [Fact]
    public void CreateManual_Should_AssignStudentAndTakeSlot()
    {
        SupervisorQuota quota = TestData.Quota();
        var studentId = Guid.NewGuid();

        Assignment assignment =
            Assignment.CreateManual(studentId, quota, _admin, "Заміна керівника", TestData.Now).Get();

        assignment.ShouldSatisfyAllConditions(
            () => assignment.Source.ShouldBe(AssignmentSource.Manual),
            () => assignment.StudentId.ShouldBe(studentId),
            () => assignment.SupervisorId.ShouldBe(quota.SupervisorId),
            () => assignment.CampaignId.ShouldBe(quota.CampaignId),
            () => assignment.CorrectedById.ShouldBe(_admin.Id),
            () => assignment.CorrectionReason.ShouldBe("Заміна керівника"));
        quota.FreeSlots().ShouldBe(0);
    }

    [Fact]
    public void CreateManual_Should_Fail_WhenAdminLacksPermission()
    {
        SupervisorQuota quota = TestData.Quota();

        Assignment.CreateManual(Guid.NewGuid(), quota, TestData.Admin(), "reason", TestData.Now)
            .ShouldFailWith(ProfileErrors.PermissionRequired(Permission.CorrectAllocation));

        quota.FreeSlots().ShouldBe(1);
    }

    [Fact]
    public void CreateManual_Should_Fail_WhenThereIsNoFreeSlot()
    {
        Assignment.CreateManual(Guid.NewGuid(), TestData.Quota(0), _admin, "reason", TestData.Now)
            .ShouldFailWith(QuotaErrors.NoFreeSlots);
    }

    [Fact]
    public void Supersede_Should_FreeSlotAndLinkReplacement()
    {
        (Assignment current, SupervisorQuota quota, Assignment replacement) = Correction();

        current.Supersede(replacement, quota).ShouldSucceed();

        current.Status.ShouldBe(AssignmentStatus.Superseded);
        replacement.ReplacesId.ShouldBe(current.Id);
        replacement.Status.ShouldBe(AssignmentStatus.Active);
        quota.FreeSlots().ShouldBe(1);
        current.DomainEvents.ShouldContain(new AssignmentSupersededDomainEvent(current.Id));
        current.Supersede(replacement, quota).ShouldFailWith(AssignmentErrors.NotActive);
    }

    [Fact]
    public void Supersede_Should_Fail_WhenReplacementIsForAnotherStudentOrItself()
    {
        (Assignment current, SupervisorQuota quota, _) = Correction();

        current.Supersede(TestData.Assignment(), quota).ShouldFailWith(AssignmentErrors.InvalidReplacement);
        current.Supersede(current, quota).ShouldFailWith(AssignmentErrors.InvalidReplacement);

        current.Status.ShouldBe(AssignmentStatus.Active);
        quota.FilledSlots.ShouldBe(1);
    }

    [Fact]
    public void Supersede_Should_Fail_WhenReplacementIsNotActive()
    {
        (Assignment current, SupervisorQuota quota, Assignment replacement) = Correction();
        current.Supersede(replacement, quota).ShouldSucceed();

        replacement.Supersede(current, quota).ShouldFailWith(AssignmentErrors.InvalidReplacement);

        replacement.Status.ShouldBe(AssignmentStatus.Active);
    }

    [Fact]
    public void Supersede_Should_Fail_WhenQuotaBelongsToAnotherSupervisor()
    {
        (Assignment current, _, Assignment replacement) = Correction();
        var other = SupervisorQuota.Create(current.CampaignId, Guid.NewGuid(), 1, TestData.Now);

        current.Supersede(replacement, other).ShouldFailWith(QuotaErrors.WrongQuota);

        current.Status.ShouldBe(AssignmentStatus.Active);
        replacement.ReplacesId.ShouldBeNull();
        other.FilledSlots.ShouldBe(0);
    }

    private (Assignment Current, SupervisorQuota Quota, Assignment Replacement) Correction()
    {
        var campaignId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var quota = SupervisorQuota.Create(campaignId, Guid.NewGuid(), 1, TestData.Now);
        var newQuota = SupervisorQuota.Create(campaignId, Guid.NewGuid(), 1, TestData.Now);

        return (
            Assignment.CreateManual(studentId, quota, _admin, "first", TestData.Now).Get(),
            quota,
            Assignment.CreateManual(studentId, newQuota, _admin, "second", TestData.Now).Get());
    }
}
