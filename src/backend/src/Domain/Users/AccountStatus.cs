namespace Domain.Users;

public enum AccountStatus
{
    PendingEmailVerification,
    Onboarding,
    Active,
    Blocked
}
