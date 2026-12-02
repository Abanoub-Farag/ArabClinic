using ArabClinic.Application.Notifications;
using ArabClinic.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
namespace ArabClinic.Infrastructure.Services;
public sealed class NotificationDeliveryWorker(IServiceScopeFactory scopes, ILogger<NotificationDeliveryWorker> logger) : BackgroundService
{
    private static readonly Action<ILogger, Exception?> DeliveryCycleFailed = LoggerMessage.Define(LogLevel.Error, new EventId(1, nameof(DeliveryCycleFailed)), "Notification delivery cycle failed.");
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested) { try { await Deliver(stoppingToken); } catch (Exception ex) { DeliveryCycleFailed(logger, ex); } await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
    }
    private async Task Deliver(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<ArabClinicDbContext>(); var sender = scope.ServiceProvider.GetRequiredService<INotificationChannelSender>();
        var pending = await db.Notifications.Include(x => x.User).Include(x => x.DeliveryLogs).Where(x => x.CreatedAt > DateTime.UtcNow.AddDays(-30)).OrderBy(x => x.CreatedAt).Take(100).ToListAsync(ct);
        foreach (var n in pending) { var pref = await db.NotificationPreferences.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == n.UserId, ct); if ((pref?.EmailEnabled ?? true) && !n.DeliveryLogs.Any(x => x.Channel == "Email" && x.DeliveryStatus == "Sent") && n.DeliveryLogs.Count(x => x.Channel == "Email") < 3) await Attempt(n, "Email", () => sender.SendEmailAsync(n.User?.Email ?? "", "ArabClinic notification", n.Message, ct), db, ct); if ((pref?.SmsEnabled ?? true) && !n.DeliveryLogs.Any(x => x.Channel == "SMS" && x.DeliveryStatus == "Sent") && n.DeliveryLogs.Count(x => x.Channel == "SMS") < 3) await Attempt(n, "SMS", () => sender.SendSmsAsync(n.User?.PhoneNumber ?? "", n.Message, ct), db, ct); }
    }
    private static async Task Attempt(Domain.Notifications.Notification notification, string channel, Func<Task<string?>> send, ArabClinicDbContext db, CancellationToken ct) { var log = new Domain.Notifications.NotificationDeliveryLog { NotificationId = notification.NotificationId, Channel = channel, SentAt = DateTime.UtcNow }; try { log.ProviderMessageId = await send(); log.DeliveryStatus = "Sent"; } catch (Exception ex) { log.DeliveryStatus = "Failed"; log.ErrorMessage = ex.Message; } db.NotificationDeliveryLogs.Add(log); await db.SaveChangesAsync(ct); }
}