using Microsoft.Extensions.Hosting;

namespace ReelRoom.Rooming;

public sealed class RoomCleanupService : BackgroundService
{
    private readonly IRoomStore _roomStore;
    private readonly ILogger<RoomCleanupService> _logger;

    public RoomCleanupService(IRoomStore roomStore, ILogger<RoomCleanupService> logger)
    {
        _roomStore = roomStore;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            var removedAt = DateTimeOffset.UtcNow;
            _roomStore.RemoveExpiredRooms(removedAt);
            _logger.LogDebug("Room cleanup executed at {Time}", removedAt);
        }
    }
}
