namespace ArabClinic.Application.Notifications;

public sealed record NotificationDto(
    int NotificationId,
    string UserId,
    string UserName,
    string Message,
    bool IsRead,
    DateTime CreatedAt,
    IReadOnlyList<DeliveryLogDto> DeliveryLogs);

public sealed record DeliveryLogDto(
    int DeliveryLogId,
    string Channel,
    string DeliveryStatus,
    string? ProviderMessageId,
    string? ErrorMessage,
    DateTime SentAt);

public sealed record NotificationPreferenceDto(bool EmailEnabled, bool SmsEnabled);

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetAllAsync(string? userId = null, CancellationToken cancellationToken = default);
    Task<bool> MarkAsReadAsync(int notificationId, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(string? userId = null, CancellationToken cancellationToken = default);
    Task<NotificationPreferenceDto> GetPreferencesAsync(string userId, CancellationToken cancellationToken = default);
    Task UpdatePreferencesAsync(string userId, NotificationPreferenceDto preferences, CancellationToken cancellationToken = default);
}