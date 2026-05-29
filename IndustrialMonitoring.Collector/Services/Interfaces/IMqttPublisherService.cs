using IndustrialMonitoring.Shared.Models;

namespace IndustrialMonitoring.Collector.Services.Interfaces;

public interface IMqttPublisherService
{
    Task PublishAsync(TagReading reading, CancellationToken cancellationToken);
}