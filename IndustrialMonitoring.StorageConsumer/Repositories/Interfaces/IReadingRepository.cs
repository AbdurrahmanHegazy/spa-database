using IndustrialMonitoring.Shared.Models;

namespace IndustrialMonitoring.StorageConsumer.Storage.Interfaces;

public interface IReadingRepository
{
    Task SaveAsync(TagReading reading, CancellationToken cancellationToken);
}