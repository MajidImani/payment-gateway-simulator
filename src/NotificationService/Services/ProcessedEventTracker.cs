using System.Collections.Concurrent;

namespace NotificationService.Services;

public interface IProcessedEventTracker
{
    bool TryMarkProcessed(string eventKey);
}

public class ProcessedEventTracker : IProcessedEventTracker
{
    private readonly ConcurrentDictionary<string, DateTime> _processedEvents = new();
    private readonly NotificationService.Configuration.NotificationSettings _settings;

    public ProcessedEventTracker(NotificationService.Configuration.NotificationSettings settings)
    {
        _settings = settings;
    }

    public bool TryMarkProcessed(string eventKey)
    {
        CleanupExpiredEntries();

        return _processedEvents.TryAdd(eventKey, DateTime.UtcNow);
    }

    private void CleanupExpiredEntries()
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-_settings.IdempotencyCacheMinutes);
        foreach (var entry in _processedEvents)
        {
            if (entry.Value < cutoff)
            {
                _processedEvents.TryRemove(entry.Key, out _);
            }
        }
    }
}
