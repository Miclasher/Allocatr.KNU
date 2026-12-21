using Domain.Users;

namespace Domain.UnitTests.Users;

public sealed class UserAccountTests
{
    [Fact]
    public void Register_Should_WaitForEmailVerification()
    {
        UserAccount user = TestData.User();

        user.Status.ShouldBe(AccountStatus.PendingEmailVerification);
        user.CreatedAt.ShouldBe(TestData.Now);
        user.IsOnboarded().ShouldBeFalse();
        user.DomainEvents.ShouldBe([new UserRegisteredDomainEvent(user.Id)]);
    }

    [Fact]
    public void VerifyEmail_Should_StartOnboarding()
    {
        UserAccount user = TestData.User();

        user.VerifyEmail(TestData.Now).ShouldSucceed();

        user.Status.ShouldBe(AccountStatus.Onboarding);
        user.EmailVerifiedAt.ShouldBe(TestData.Now);
        user.DomainEvents.ShouldContain(new UserEmailVerifiedDomainEvent(user.Id));
    }

    [Fact]
    public void VerifyEmail_Should_Fail_WhenAlreadyVerified()
    {
        UserAccount user = TestData.User();
        user.VerifyEmail(TestData.Now).ShouldSucceed();

        user.VerifyEmail(TestData.Now).ShouldFailWith(UserErrors.EmailVerificationNotPending);
    }

    [Fact]
    public void CompleteOnboarding_Should_ActivateUser()
    {
        UserAccount user = TestData.User();
        user.VerifyEmail(TestData.Now).ShouldSucceed();

        user.CompleteOnboarding(TestData.Now).ShouldSucceed();

        user.Status.ShouldBe(AccountStatus.Active);
        user.IsOnboarded().ShouldBeTrue();
        user.DomainEvents.ShouldContain(new UserOnboardingCompletedDomainEvent(user.Id));
        user.CompleteOnboarding(TestData.Now).ShouldFailWith(UserErrors.NotOnboarding);
    }

    [Fact]
    public void CompleteOnboarding_Should_Fail_WhenEmailIsNotVerified()
    {
        TestData.User().CompleteOnboarding(TestData.Now).ShouldFailWith(UserErrors.NotOnboarding);
    }

    [Fact]
    public void Block_Should_BlockOnce()
    {
        UserAccount user = TestData.User();

        user.Block().ShouldSucceed();

        user.Status.ShouldBe(AccountStatus.Blocked);
        user.DomainEvents.ShouldContain(new UserBlockedDomainEvent(user.Id));
        user.Block().ShouldFailWith(UserErrors.Blocked);
        user.VerifyEmail(TestData.Now).ShouldFailWith(UserErrors.EmailVerificationNotPending);
    }

    [Fact]
    public void RecordLogin_Should_SetLastLogin()
    {
        UserAccount user = TestData.User();

        user.RecordLogin(TestData.Now);

        user.LastLoginAt.ShouldBe(TestData.Now);
    }

    [Fact]
    public void AddProfile_Should_GrantRole()
    {
        UserAccount user = TestData.User();
        var student = StudentProfile.Create(user.Id, Guid.NewGuid(), "KB1", TestData.Now);

        user.AddProfile(student).ShouldSucceed();

        user.HasRole(RoleType.Student).ShouldBeTrue();
        user.HasRole(RoleType.Admin).ShouldBeFalse();
        user.Profiles.ShouldBe([student]);
        user.DomainEvents.ShouldContain(new RoleGrantedDomainEvent(user.Id, RoleType.Student));
    }

    [Fact]
    public void AddProfile_Should_Fail_WhenRoleAlreadyHasProfile()
    {
        UserAccount user = TestData.User();
        user.AddProfile(StudentProfile.Create(user.Id, Guid.NewGuid(), "KB1", TestData.Now)).ShouldSucceed();

        user.AddProfile(StudentProfile.Create(user.Id, Guid.NewGuid(), "KB2", TestData.Now))
            .ShouldFailWith(ProfileErrors.AlreadyExists(RoleType.Student));
    }

    [Fact]
    public void AddProfile_Should_Fail_WhenProfileBelongsToAnotherUser()
    {
        TestData.User().AddProfile(TestData.Student()).ShouldFailWith(ProfileErrors.BelongsToAnotherUser);
    }

    [Fact]
    public void HasRole_Should_BeFalse_WhenProfileIsRevoked()
    {
        UserAccount user = TestData.User();
        var admin = AdminProfile.Create(user.Id, [], null, TestData.Now);
        user.AddProfile(admin).ShouldSucceed();

        admin.Revoke(TestData.Now).ShouldSucceed();

        user.HasRole(RoleType.Admin).ShouldBeFalse();
    }
}
