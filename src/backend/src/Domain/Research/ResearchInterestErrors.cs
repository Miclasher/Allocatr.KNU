using SharedKernel;

namespace Domain.Research;

public static class ResearchInterestErrors
{
    public static Error NotFound(Guid interestId) => Error.NotFound(
        "ResearchInterests.NotFound",
        $"The research interest with the Id = '{interestId}' was not found");
}
