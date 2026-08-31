namespace NotificationService.Configuration;

public class NotificationSettings
{
    public int CallbackTimeoutSeconds { get; set; } = 10;
    public int ConsumerPollingIntervalMs { get; set; } = 1000;
    public int MaxRetryAttempts { get; set; } = 3;
    public int IdempotencyCacheMinutes { get; set; } = 60;
}
