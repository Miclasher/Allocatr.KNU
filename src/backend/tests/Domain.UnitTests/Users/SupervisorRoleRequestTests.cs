using Domain.Users;

namespace Domain.UnitTests.Users;

public sealed class SupervisorRoleRequestTests
{
    private readonly AdminProfile _admin = TestData.Admin(Permission.VerifySupervisors);

    private readonly SupervisorRoleRequest _request = SupervisorRoleRequest.Submit(
        Guid.NewGuid(), Guid.NewGuid(), "доцент", "Викладаю на кафедрі", TestData.Now);

    [Fact]
    public void Submit_Should_CreatePendingRequest()
    {
        _request.Status.ShouldBe(RequestStatus.Pending);
        _request.SubmittedAt.ShouldBe(TestData.Now);
        _request.DomainEvents.ShouldBe([new SupervisorRoleRequestSubmittedDomainEvent(_request.Id)]);
    }

    [Fact]
    public void Approve_Should_RecordReview()
    {
        _request.Approve(_admin, TestData.Now).ShouldSucceed();

        _request.Status.ShouldBe(RequestStatus.Approved);
        _request.ReviewedById.ShouldBe(_admin.Id);
        _request.ReviewedAt.ShouldBe(TestData.Now);
        _request.ReviewComment.ShouldBeNull();
        _request.DomainEvents.ShouldContain(new SupervisorRoleRequestApprovedDomainEvent(_request.Id));
    }

    [Fact]
    public void Reject_Should_RecordReason()
    {
        _request.Reject(_admin, "Не працює на кафедрі", TestData.Now).ShouldSucceed();

        _request.Status.ShouldBe(RequestStatus.Rejected);
        _request.ReviewComment.ShouldBe("Не працює на кафедрі");
        _request.DomainEvents.ShouldContain(new SupervisorRoleRequestRejectedDomainEvent(_request.Id));
    }

    [Fact]
    public void Review_Should_Fail_WhenAlreadyReviewed()
    {
        _request.Approve(_admin, TestData.Now).ShouldSucceed();

        _request.Approve(_admin, TestData.Now).ShouldFailWith(SupervisorRoleRequestErrors.NotPending);
        _request.Reject(_admin, "reason", TestData.Now).ShouldFailWith(SupervisorRoleRequestErrors.NotPending);
        _request.Status.ShouldBe(RequestStatus.Approved);
    }

    [Fact]
    public void Review_Should_Fail_WhenAdminLacksPermission()
    {
        AdminProfile admin = TestData.Admin(Permission.ManageGpa);
        Error error = ProfileErrors.PermissionRequired(Permission.VerifySupervisors);

        _request.Approve(admin, TestData.Now).ShouldFailWith(error);
        _request.Reject(admin, "reason", TestData.Now).ShouldFailWith(error);
        _request.Status.ShouldBe(RequestStatus.Pending);
    }
}
