namespace Domain.Campaigns;

public sealed record CampaignDetails(
    string Title,
    WorkType WorkType,
    string AcademicYear,
    int TargetStudyYear,
    int MaxPreferences,
    int InviteLimitPerSupervisor);
