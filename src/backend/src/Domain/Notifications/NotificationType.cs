namespace Domain.Notifications;

public enum NotificationType
{
    InvitationReceived,
    InvitationAccepted,
    InvitationDeclined,
    InvitationRevoked,
    ApplicationReceived,
    ApplicationAccepted,
    ApplicationRejected,
    SupervisorVerified,
    SupervisorRequestRejected,
    QuotaDecided,
    StageChanged,
    DeadlineReminder,
    TopicSubmitted,
    TopicDecided,
    DocumentSignatureRequired
}
