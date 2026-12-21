namespace Domain.Notifications;

public sealed record NotificationContent(
    string Title,
    string? Body = null,
    string? Link = null,
    string? Payload = null);
