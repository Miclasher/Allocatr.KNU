using SharedKernel;

namespace Domain.Users;

public static class ProfileErrors
{
    public static readonly Error AlreadyActive = Error.Conflict(
        "Profiles.AlreadyActive",
        "The profile is already active");

    public static readonly Error AlreadyRevoked = Error.Conflict(
        "Profiles.AlreadyRevoked",
        "The profile is already revoked");

    public static readonly Error BelongsToAnotherUser = Error.Conflict(
        "Profiles.BelongsToAnotherUser",
        "The profile belongs to another user");

    public static readonly Error AlreadyVerified = Error.Conflict(
        "Profiles.AlreadyVerified",
        "The supervisor is already verified");

    public static readonly Error NotVerified = Error.Conflict(
        "Profiles.NotVerified",
        "The supervisor isn't verified");

    public static Error AlreadyExists(RoleType role) => Error.Conflict(
        "Profiles.AlreadyExists",
        $"The user already has a profile for the role '{role}'");

    public static Error PermissionRequired(Permission permission) => Error.Conflict(
        "Profiles.PermissionRequired",
        $"The administrator needs the permission '{permission}'");

    public static Error NotFound(Guid profileId) => Error.NotFound(
        "Profiles.NotFound",
        $"The profile with the Id = '{profileId}' was not found");
}
