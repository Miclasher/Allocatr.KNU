using Domain.Research;
using Domain.Structure;
using Domain.Users;

namespace Domain.UnitTests.Users;

public sealed class ProfileTests
{
    [Fact]
    public void Revoke_Should_DeactivateOnce()
    {
        StudentProfile profile = TestData.Student();

        profile.Revoke(TestData.Now).ShouldSucceed();

        profile.IsActive.ShouldBeFalse();
        profile.RevokedAt.ShouldBe(TestData.Now);
        profile.DomainEvents.ShouldBe([new RoleRevokedDomainEvent(profile.UserId, RoleType.Student)]);
        profile.Revoke(TestData.Now).ShouldFailWith(ProfileErrors.AlreadyRevoked);
    }

    [Fact]
    public void Activate_Should_RestoreRevokedProfile()
    {
        StudentProfile profile = TestData.Student();
        profile.Revoke(TestData.Now).ShouldSucceed();
        DateTime later = TestData.Now.AddDays(1);

        profile.Activate(later).ShouldSucceed();

        profile.IsActive.ShouldBeTrue();
        profile.GrantedAt.ShouldBe(later);
        profile.RevokedAt.ShouldBeNull();
        profile.DomainEvents.ShouldContain(new RoleGrantedDomainEvent(profile.UserId, RoleType.Student));
        profile.Activate(later).ShouldFailWith(ProfileErrors.AlreadyActive);
    }

    [Fact]
    public void UpdateDetails_Should_ReplaceDetails()
    {
        StudentProfile profile = TestData.Student();

        profile.UpdateDetails("bio", "statement", ["https://github.com/x"]);

        profile.Bio.ShouldBe("bio");
        profile.ResearchStatement.ShouldBe("statement");
        profile.ContactLinks.ShouldBe(["https://github.com/x"]);
        profile.DomainEvents.ShouldBe([new ProfileChangedDomainEvent(profile.Id)]);
    }

    [Fact]
    public void SetInterests_Should_ReplaceWithDistinctInterests()
    {
        StudentProfile profile = TestData.Student();
        var ai = ResearchInterest.Create("AI");
        var databases = ResearchInterest.Create("Databases");
        profile.SetInterests([databases]);

        profile.SetInterests([ai, ai]);

        profile.Interests.ShouldBe([ai]);
        profile.DomainEvents.ShouldContain(new ProfileChangedDomainEvent(profile.Id));
    }

    [Fact]
    public void SetEmbedding_Should_StoreVectorAndTime()
    {
        StudentProfile profile = TestData.Student();

        profile.SetEmbedding([1f], TestData.Now);

        profile.Embedding.ShouldBe([1f]);
        profile.EmbeddingUpdatedAt.ShouldBe(TestData.Now);
    }

    [Fact]
    public void SetGpa_Should_StoreGpaAndAdmin()
    {
        StudentProfile student = TestData.Student();
        AdminProfile admin = TestData.Admin(Permission.ManageGpa);
        student.Gpa.ShouldBeNull();

        student.SetGpa(91.5m, admin, TestData.Now).ShouldSucceed();

        student.Gpa.ShouldBe(91.5m);
        student.GpaUpdatedAt.ShouldBe(TestData.Now);
        student.GpaUpdatedById.ShouldBe(admin.Id);
        student.DomainEvents.ShouldBe([new StudentGpaChangedDomainEvent(student.Id)]);
    }

    [Fact]
    public void SetGpa_Should_ClearGpa_WhenNull()
    {
        StudentProfile student = TestData.Student();
        AdminProfile admin = TestData.Admin(Permission.ManageGpa);
        student.SetGpa(91.5m, admin, TestData.Now).ShouldSucceed();

        student.SetGpa(null, admin, TestData.Now).ShouldSucceed();

        student.Gpa.ShouldBeNull();
    }

    [Fact]
    public void SetGpa_Should_Fail_WhenAdminLacksPermission()
    {
        StudentProfile student = TestData.Student();

        student.SetGpa(91.5m, TestData.Admin(Permission.ManageCampaigns), TestData.Now)
            .ShouldFailWith(ProfileErrors.PermissionRequired(Permission.ManageGpa));

        student.Gpa.ShouldBeNull();
    }

    [Fact]
    public void Can_Should_RequireActiveProfileWithPermission()
    {
        AdminProfile admin = TestData.Admin(Permission.ManageGpa, Permission.ManageGpa);

        admin.Permissions.ShouldBe([Permission.ManageGpa]);
        admin.Can(Permission.ManageGpa).ShouldBeTrue();
        admin.Can(Permission.ViewAuditLog).ShouldBeFalse();

        admin.Revoke(TestData.Now).ShouldSucceed();
        admin.Can(Permission.ManageGpa).ShouldBeFalse();
    }

    [Fact]
    public void Verify_Should_VerifySupervisorOnce()
    {
        SupervisorProfile supervisor = TestData.Supervisor(verified: false);
        supervisor.IsVerified().ShouldBeFalse();

        supervisor.Verify(TestData.Now).ShouldSucceed();

        supervisor.IsVerified().ShouldBeTrue();
        supervisor.VerifiedAt.ShouldBe(TestData.Now);
        supervisor.DomainEvents.ShouldBe([new SupervisorVerifiedDomainEvent(supervisor.Id, supervisor.UserId)]);
        supervisor.Verify(TestData.Now).ShouldFailWith(ProfileErrors.AlreadyVerified);
    }

    [Fact]
    public void RevokeVerification_Should_RevokeOnce()
    {
        SupervisorProfile supervisor = TestData.Supervisor();

        supervisor.RevokeVerification().ShouldSucceed();

        supervisor.VerificationStatus.ShouldBe(VerificationStatus.Revoked);
        supervisor.VerifiedAt.ShouldBeNull();
        supervisor.IsVerified().ShouldBeFalse();
        supervisor.DomainEvents.ShouldContain(
            new SupervisorVerificationRevokedDomainEvent(supervisor.Id, supervisor.UserId));
        supervisor.RevokeVerification().ShouldFailWith(ProfileErrors.NotVerified);
    }

    [Fact]
    public void IsVerified_Should_BeFalse_WhenProfileIsRevoked()
    {
        SupervisorProfile supervisor = TestData.Supervisor();

        supervisor.Revoke(TestData.Now).ShouldSucceed();

        supervisor.IsVerified().ShouldBeFalse();
    }

    [Fact]
    public void AddDepartment_Should_IgnoreDuplicates()
    {
        SupervisorProfile supervisor = TestData.Supervisor();
        Department department = TestData.Department();

        supervisor.AddDepartment(department);
        supervisor.AddDepartment(department);

        supervisor.Departments.Count.ShouldBe(2);
    }

    [Fact]
    public void UpdatePosition_Should_ReplacePosition()
    {
        SupervisorProfile supervisor = TestData.Supervisor();

        supervisor.UpdatePosition("професор", "д.т.н.", "професор");

        supervisor.Position.ShouldBe("професор");
        supervisor.AcademicDegree.ShouldBe("д.т.н.");
        supervisor.AcademicTitle.ShouldBe("професор");
    }
}
