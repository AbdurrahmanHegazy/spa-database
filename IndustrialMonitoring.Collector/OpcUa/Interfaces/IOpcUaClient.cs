using IndustrialMonitoring.Collector.OpcUa.Models;
using IndustrialMonitoring.Shared.Models;

namespace IndustrialMonitoring.Collector.OpcUa.Interfaces;

public interface IOpcUaClient
{
    Task<DiscoveredOpcUaSection?> DiscoverSectionAsync(string sectionNodeId, CancellationToken cancellationToken);
    Task ConnectAsync(CancellationToken cancellationToken);
    Task<TagReading?> ReadTagAsync(string tagName, CancellationToken cancellationToken);
    Task BrowseRootAsync(CancellationToken cancellationToken);
    Task SearchAsync(string searchText, CancellationToken cancellationToken);
    Task BrowseNodeAsync(string nodeIdText, CancellationToken cancellationToken);
    Task<DiscoveredOpcUaProject?> DiscoverProjectAsync(string rootNodeId, CancellationToken cancellationToken);

    Task AddTagSubscriptionAsync(
        string tagNodeId,
        Action<TagReading> onValueChanged,
        CancellationToken cancellationToken);

    Task RemoveTagSubscriptionAsync(
        string tagNodeId,
        CancellationToken cancellationToken);

    IReadOnlyCollection<string> GetSubscribedTagNodeIds();

    Task<bool> CheckConnectionHealthAsync(CancellationToken cancellationToken);

    Task StopSubscriptionAsync(CancellationToken cancellationToken);
}