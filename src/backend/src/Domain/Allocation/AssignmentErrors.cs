using SharedKernel;

namespace Domain.Allocation;

public static class AssignmentErrors
{
    public static readonly Error StudentAlreadyAssigned = Error.Conflict(
        "Assignments.StudentAlreadyAssigned",
        "The student is already assigned to a supervisor");

    public static readonly Error NotActive = Error.Conflict(
        "Assignments.NotActive",
        "The assignment isn't active");

    public static readonly Error InvalidReplacement = Error.Conflict(
        "Assignments.InvalidReplacement",
        "An assignment can only be replaced by another active one of the same student in the same campaign");

    public static Error NotFound(Guid assignmentId) => Error.NotFound(
        "Assignments.NotFound",
        $"The assignment with the Id = '{assignmentId}' was not found");
}
