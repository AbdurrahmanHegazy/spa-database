namespace IndustrialMonitoring.StorageConsumer.Repositories.Interfaces;

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken);
}