using SharedKernel;

namespace Domain.Allocation;

public static class InvitationErrors
{
    public static readonly Error LimitReached = Error.Conflict(
        "Invitations.LimitReached",
        "The supervisor has used all invitations of the campaign");

    public static readonly Error StudentAlreadyAssigned = Error.Conflict(
        "Invitations.StudentAlreadyAssigned",
        "The student is already assigned to a supervisor");

    public static readonly Error InvalidExpiry = Error.Problem(
        "Invitations.InvalidExpiry",
        "The invitation must expire in the future and no later than the end of the invitation stage");

    public static readonly Error NotPending = Error.Conflict(
        "Invitations.NotPending",
        "The invitation has already been answered or revoked");

    public static readonly Error Expired = Error.Conflict(
        "Invitations.Expired",
        "The invitation has expired");

    public static Error NotFound(Guid invitationId) => Error.NotFound(
        "Invitations.NotFound",
        $"The invitation with the Id = '{invitationId}' was not found");
}
