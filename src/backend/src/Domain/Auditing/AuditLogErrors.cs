using SharedKernel;

namespace Domain.Auditing;

public static class AuditLogErrors
{
    public static Error NotFound(Guid entryId) => Error.NotFound(
        "Audit.NotFound",
        $"The audit log entry with the Id = '{entryId}' was not found");
}
