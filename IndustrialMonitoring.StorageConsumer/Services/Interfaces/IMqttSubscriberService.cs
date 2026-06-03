namespace IndustrialMonitoring.StorageConsumer.Services.Interfaces;

public interface IMqttSubscriberService
{
    Task StartAsync(CancellationToken cancellationToken);
}