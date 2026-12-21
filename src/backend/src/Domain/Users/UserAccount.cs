using SharedKernel;

namespace Domain.Users;

public sealed class UserAccount : Entity<Guid>
{
    private readonly List<Profile> _profiles = [];

    private UserAccount(Email corpEmail, string firstName, string lastName, string? middleName, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        CorpEmail = corpEmail;
        FirstName = firstName;
        LastName = lastName;
        MiddleName = middleName;
        Status = AccountStatus.PendingEmailVerification;
        CreatedAt = utcNow;
    }

    // For EF Core
    private UserAccount()
    {
    }

    public Email CorpEmail { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string? MiddleName { get; private set; }
    public AccountStatus Status { get; private set; }
    public DateTime? EmailVerifiedAt { get; private set; }
    public DateTime? OnboardingCompletedAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public IReadOnlyCollection<Profile> Profiles => _profiles.AsReadOnly();

    public static UserAccount Register(
        Email corpEmail,
        string firstName,
        string lastName,
        string? middleName,
        DateTime utcNow)
    {
        var user = new UserAccount(corpEmail, firstName, lastName, middleName, utcNow);
        user.Raise(new UserRegisteredDomainEvent(user.Id));

        return user;
    }

    public bool HasRole(RoleType role) => _profiles.Any(profile => profile.Role == role && profile.IsActive);

    public bool IsOnboarded() => OnboardingCompletedAt is not null;

    public Result VerifyEmail(DateTime utcNow)
    {
        if (Status != AccountStatus.PendingEmailVerification)
        {
            return UserErrors.EmailVerificationNotPending;
        }

        Status = AccountStatus.Onboarding;
        EmailVerifiedAt = utcNow;
        Raise(new UserEmailVerifiedDomainEvent(Id));

        return new Success();
    }

    public Result CompleteOnboarding(DateTime utcNow)
    {
        if (Status != AccountStatus.Onboarding)
        {
            return UserErrors.NotOnboarding;
        }

        Status = AccountStatus.Active;
        OnboardingCompletedAt = utcNow;
        Raise(new UserOnboardingCompletedDomainEvent(Id));

        return new Success();
    }

    /// <summary>Adds the user's profile for a role. A revoked profile is reactivated with <see cref="Profile.Activate"/> instead.</summary>
    public Result AddProfile(Profile profile)
    {
        if (profile.UserId != Id)
        {
            return ProfileErrors.BelongsToAnotherUser;
        }

        if (_profiles.Any(existing => existing.Role == profile.Role))
        {
            return ProfileErrors.AlreadyExists(profile.Role);
        }

        _profiles.Add(profile);
        Raise(new RoleGrantedDomainEvent(Id, profile.Role));

        return new Success();
    }

    public void RecordLogin(DateTime utcNow) => LastLoginAt = utcNow;

    public Result Block()
    {
        if (Status == AccountStatus.Blocked)
        {
            return UserErrors.Blocked;
        }

        Status = AccountStatus.Blocked;
        Raise(new UserBlockedDomainEvent(Id));

        return new Success();
    }
}
