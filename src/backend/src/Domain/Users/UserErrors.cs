using SharedKernel;

namespace Domain.Users;

public static class UserErrors
{
    public static readonly Error InvalidEmail = Error.Problem(
        "Users.InvalidEmail",
        "The email address is not valid");

    public static readonly Error EmailDomainNotAllowed = Error.Problem(
        "Users.EmailDomainNotAllowed",
        "Only @knu.ua and @student.knu.ua emails are accepted");

    public static readonly Error EmailTaken = Error.Conflict(
        "Users.EmailTaken",
        "The email is already registered");

    public static readonly Error EmailVerificationNotPending = Error.Conflict(
        "Users.EmailVerificationNotPending",
        "The account isn't waiting for email verification");

    public static readonly Error NotOnboarding = Error.Conflict(
        "Users.NotOnboarding",
        "The account isn't in the onboarding state");

    public static readonly Error Blocked = Error.Conflict(
        "Users.Blocked",
        "The account is blocked");

    public static Error NotFound(Guid userId) => Error.NotFound(
        "Users.NotFound",
        $"The user with the Id = '{userId}' was not found");
}
