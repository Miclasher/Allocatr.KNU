using SharedKernel;

namespace Domain.Users;

public static class SupervisorRoleRequestErrors
{
    public static readonly Error NotPending = Error.Conflict(
        "SupervisorRequests.NotPending",
        "The request has already been reviewed or cancelled");

    public static Error NotFound(Guid requestId) => Error.NotFound(
        "SupervisorRequests.NotFound",
        $"The supervisor role request with the Id = '{requestId}' was not found");
}
