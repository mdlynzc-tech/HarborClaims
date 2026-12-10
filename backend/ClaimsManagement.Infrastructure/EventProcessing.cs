using System.Threading.Channels;
using ClaimsManagement.Application;
using ClaimsManagement.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ClaimsManagement.Infrastructure;

public class EventQueue : IEventPublisher
{
    private readonly Channel<ClaimEvent> channel = Channel.CreateBounded<ClaimEvent>(new BoundedChannelOptions(256)
    { SingleReader = true, SingleWriter = false, FullMode = BoundedChannelFullMode.Wait });
    public bool TryPublish(ClaimEvent notification) => channel.Writer.TryWrite(notification);
    public IAsyncEnumerable<ClaimEvent> Read(CancellationToken ct) => channel.Reader.ReadAllAsync(ct);
}
public class NotificationWorker(EventQueue queue, IServiceScopeFactory scopes, ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.Read(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
                if (await db.ProcessedEvents.AnyAsync(x => x.Id == message.EventId, stoppingToken)) continue;
                db.ProcessedEvents.Add(new ProcessedEvent { Id = message.EventId, ClaimId = message.ClaimId, EventType = message.EventType,
                    Message = $"Simulated notification processed: {message.EventType}. No email, SMS or payment was sent." });
                await db.SaveChangesAsync(stoppingToken);
                logger.LogInformation("Processed simulated notification {EventType} for {ClaimId}", message.EventType, message.ClaimId);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Secondary event processing failed; core claim remains committed"); }
        }
    }
}
