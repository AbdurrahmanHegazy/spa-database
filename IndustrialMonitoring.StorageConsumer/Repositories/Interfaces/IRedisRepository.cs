using IndustrialMonitoring.Shared.Models;

namespace IndustrialMonitoring.StorageConsumer.Storage.Interfaces;

public interface IRedisRepository
{
    Task SaveLatestAsync(TagReading reading);
}