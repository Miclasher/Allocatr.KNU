using SharedKernel;

namespace Domain.Notifications;

public static class NotificationErrors
{
    public static Error NotFound(Guid notificationId) => Error.NotFound(
        "Notifications.NotFound",
        $"The notification with the Id = '{notificationId}' was not found");
}
