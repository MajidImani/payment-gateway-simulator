namespace NotificationService.Configuration;

public class NotificationSettings
{
    public int CallbackTimeoutSeconds { get; set; } = 10;
    public int ConsumerPollingIntervalMs { get; set; } = 1000;
}
