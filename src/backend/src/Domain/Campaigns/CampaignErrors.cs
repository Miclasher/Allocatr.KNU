using SharedKernel;

namespace Domain.Campaigns;

public static class CampaignErrors
{
    public static readonly Error ProgramsRequired = Error.Problem(
        "Campaigns.ProgramsRequired",
        "A campaign must target at least one program");

    public static readonly Error StagesRequired = Error.Problem(
        "Campaigns.StagesRequired",
        "A campaign must have at least one stage");

    public static readonly Error DuplicateStage = Error.Problem(
        "Campaigns.DuplicateStage",
        "A campaign can't have two stages of the same type");

    public static readonly Error InvalidStagePeriod = Error.Problem(
        "Campaigns.InvalidStagePeriod",
        "A stage must end after it starts");

    public static readonly Error NotDraft = Error.Conflict(
        "Campaigns.NotDraft",
        "The campaign is no longer a draft");

    public static readonly Error NotActive = Error.Conflict(
        "Campaigns.NotActive",
        "The campaign isn't active");

    public static readonly Error NoNextStage = Error.Conflict(
        "Campaigns.NoNextStage",
        "The campaign has no further stage to open");

    public static readonly Error StageClosed = Error.Conflict(
        "Campaigns.StageClosed",
        "The campaign stage for this action isn't open");

    public static Error NotFound(Guid campaignId) => Error.NotFound(
        "Campaigns.NotFound",
        $"The campaign with the Id = '{campaignId}' was not found");
}
