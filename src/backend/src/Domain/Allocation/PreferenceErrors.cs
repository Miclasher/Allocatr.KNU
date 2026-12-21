using SharedKernel;

namespace Domain.Allocation;

public static class PreferenceErrors
{
    public static readonly Error NotDraft = Error.Conflict(
        "Preferences.NotDraft",
        "The preference list has already been submitted");

    public static readonly Error NotSubmitted = Error.Conflict(
        "Preferences.NotSubmitted",
        "The preference list isn't submitted");

    public static readonly Error Locked = Error.Conflict(
        "Preferences.Locked",
        "The preference list is locked because the student is already assigned");

    public static readonly Error AlreadyReviewed = Error.Conflict(
        "Preferences.AlreadyReviewed",
        "The preference list can't be edited after a supervisor's decision");

    public static readonly Error WrongList = Error.Conflict(
        "Preferences.WrongList",
        "The preference list belongs to another student or campaign");

    public static readonly Error Empty = Error.Problem(
        "Preferences.Empty",
        "The preference list has no supervisors");

    public static readonly Error TooManyItems = Error.Problem(
        "Preferences.TooManyItems",
        "The preference list is longer than the campaign allows");

    public static readonly Error DuplicateSupervisor = Error.Problem(
        "Preferences.DuplicateSupervisor",
        "The preference list contains the same supervisor twice");

    public static readonly Error ApplicationNotPending = Error.Conflict(
        "Applications.NotPending",
        "The application isn't waiting for a decision");

    public static Error ApplicationNotFound(Guid preferenceItemId) => Error.NotFound(
        "Applications.NotFound",
        $"The application with the Id = '{preferenceItemId}' was not found");
}
