using SharedKernel;

namespace Domain.Campaigns;

public static class QuotaErrors
{
    public static readonly Error NoFreeSlots = Error.Conflict(
        "Quotas.NoFreeSlots",
        "The supervisor has no free slots");

    public static readonly Error BelowFilledSlots = Error.Conflict(
        "Quotas.BelowFilledSlots",
        "The number of slots can't be lower than the number of assigned students");

    public static Error NotFound(Guid quotaId) => Error.NotFound(
        "Quotas.NotFound",
        $"The quota with the Id = '{quotaId}' was not found");
}
