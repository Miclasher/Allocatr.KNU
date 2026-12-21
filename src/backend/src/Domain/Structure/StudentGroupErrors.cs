using SharedKernel;

namespace Domain.Structure;

public static class StudentGroupErrors
{
    public static readonly Error DepartmentNotInProgram = Error.Conflict(
        "Groups.DepartmentNotInProgram",
        "The department doesn't support the group's program");

    public static Error NotFound(Guid groupId) => Error.NotFound(
        "Groups.NotFound",
        $"The group with the Id = '{groupId}' was not found");
}
