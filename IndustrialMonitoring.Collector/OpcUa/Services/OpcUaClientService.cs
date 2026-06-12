using System.IO;
using System.Text;
using IndustrialMonitoring.Collector.Configurations;
using IndustrialMonitoring.Collector.OpcUa.Interfaces;
using IndustrialMonitoring.Collector.OpcUa.Models;
using IndustrialMonitoring.Shared.Models;
using Microsoft.Extensions.Options;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace IndustrialMonitoring.Collector.OpcUa.Services;

public class OpcUaClientService : IOpcUaClient
{
    private readonly ILogger<OpcUaClientService> _logger;
    private readonly OpcUaSettings _settings;

    private Session? _session;
    private Subscription? _subscription;
    private volatile bool _isSessionHealthy;

    private readonly Dictionary<string, MonitoredItem> _monitoredItems = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Action<TagReading>> _subscriptionCallbacks = new(StringComparer.Ordinal);

    private bool IsConnected => _session is { Connected: true } && _isSessionHealthy;

    public OpcUaClientService(
        IOptions<OpcUaSettings> options,
        ILogger<OpcUaClientService> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<DiscoveredOpcUaProject?> DiscoverProjectAsync(
        string rootNodeId,
        CancellationToken cancellationToken)
    {
        if (_session is null)
        {
            throw new InvalidOperationException("OPC UA session is not connected.");
        }

        var rootNode = ExpandedNodeId.ToNodeId(rootNodeId, _session.NamespaceUris);

        if (rootNode is null)
        {
            _logger.LogWarning("Could not parse root node id {RootNodeId}", rootNodeId);
            return null;
        }

        var project = new DiscoveredOpcUaProject
        {
            Name = "Discovered OPC UA Project",
            EndpointUrl = _settings.EndpointUrl ?? string.Empty,
            RootNodeId = rootNodeId
        };

        var rootDiscoveredNode = BuildDiscoveredNode(_session, rootNode, depth: 0);

        await DiscoverChildrenRecursiveAsync(
            _session,
            rootNode,
            rootDiscoveredNode,
            currentDepth: 0,
            maxDepth: 4,
            cancellationToken,
            new HashSet<string>(StringComparer.Ordinal));

        project.Nodes.Add(rootDiscoveredNode);

        return project;
    }

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        if (_session is not null)
        {
            if (_session.Connected)
            {
                var healthy = await CheckConnectionHealthAsync(cancellationToken);

                if (healthy)
                {
                    return;
                }
            }

            await DisposeSessionAsync();
        }

        var config = new ApplicationConfiguration
        {
            ApplicationName = "IndustrialMonitoringCollector",
            ApplicationUri = $"urn:{System.Net.Dns.GetHostName()}:IndustrialMonitoringCollector",
            ApplicationType = ApplicationType.Client,
            SecurityConfiguration = new SecurityConfiguration
            {
                ApplicationCertificate = new CertificateIdentifier
                {
                    StoreType = "Directory",
                    StorePath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "IndustrialMonitoringCollector",
                        "pki",
                        "own"),
                    SubjectName = "CN=IndustrialMonitoringCollector"
                },
                TrustedIssuerCertificates = new CertificateTrustList
                {
                    StoreType = "Directory",
                    StorePath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "IndustrialMonitoringCollector",
                        "pki",
                        "issuer")
                },
                TrustedPeerCertificates = new CertificateTrustList
                {
                    StoreType = "Directory",
                    StorePath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "IndustrialMonitoringCollector",
                        "pki",
                        "trusted")
                },
                RejectedCertificateStore = new CertificateTrustList
                {
                    StoreType = "Directory",
                    StorePath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "IndustrialMonitoringCollector",
                        "pki",
                        "rejected")
                },
                AutoAcceptUntrustedCertificates = true,
                RejectSHA1SignedCertificates = false,
                MinimumCertificateKeySize = 1024
            },
            TransportQuotas = new TransportQuotas
            {
                OperationTimeout = 15000
            },
            ClientConfiguration = new ClientConfiguration
            {
                DefaultSessionTimeout = 60000
            }
        };

        await config.Validate(ApplicationType.Client);

        EndpointDescription selectedEndpoint;

        using (var discoveryClient = DiscoveryClient.Create(new Uri(_settings.EndpointUrl)))
        {
            var endpoints = await discoveryClient.GetEndpointsAsync(null);

            selectedEndpoint = endpoints
                .Where(endpoint =>
                    endpoint.EndpointUrl.StartsWith(_settings.EndpointUrl, StringComparison.OrdinalIgnoreCase) &&
                    endpoint.SecurityMode == MessageSecurityMode.None &&
                    endpoint.SecurityPolicyUri == SecurityPolicies.None)
                .FirstOrDefault()
                ?? throw new Exception("No matching OPC UA endpoint found for Security=None.");
        }

        var endpointConfiguration = EndpointConfiguration.Create(config);
        var configuredEndpoint = new ConfiguredEndpoint(
            null,
            selectedEndpoint,
            endpointConfiguration);

        IUserIdentity identity;

        if (!string.IsNullOrWhiteSpace(_settings.Username))
        {
            identity = new UserIdentity(
                _settings.Username,
                Encoding.UTF8.GetBytes(_settings.Password ?? string.Empty));
        }
        else
        {
            identity = new UserIdentity(new AnonymousIdentityToken());
        }

        _session = await Session.Create(
            config,
            configuredEndpoint,
            false,
            "IndustrialMonitoringCollectorSession",
            60000,
            identity,
            null);

        _session.KeepAlive += OnSessionKeepAlive;
        _isSessionHealthy = false;

        _logger.LogInformation(
            "Connected to OPC UA endpoint: {EndpointUrl}",
            selectedEndpoint.EndpointUrl);

        var stabilized = await WaitForStableConnectionAsync(cancellationToken);

        if (!stabilized)
        {
            await DisposeSessionAsync();

            throw new InvalidOperationException(
                "OPC UA session connected but did not become stable within the allowed time.");
        }

        _logger.LogInformation("OPC UA connection stabilization completed successfully.");
        if (_subscriptionCallbacks.Count > 0)
        {
            await RestoreSubscriptionsAsync(cancellationToken);

            _logger.LogInformation(
                "OPC UA subscriptions restored after reconnect. Count: {Count}",
                _subscriptionCallbacks.Count);
        }
    }


    private async Task<bool> WaitForStableConnectionAsync(CancellationToken cancellationToken)
    {
        var delaysMs = new[] { 1000, 2000, 3000 };

        foreach (var delayMs in delaysMs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await Task.Delay(delayMs, cancellationToken);

            var isHealthy = await CheckConnectionHealthAsync(cancellationToken);

            if (isHealthy)
            {
                _logger.LogInformation(
                    "OPC UA connection became stable after waiting {DelayMs} ms.",
                    delayMs);

                return true;
            }

            _logger.LogWarning(
                "OPC UA connection is not stable yet after waiting {DelayMs} ms.",
                delayMs);
        }

        return false;
    }
    public async Task<bool> CheckConnectionHealthAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_session is null || !_session.Connected)
        {
            _isSessionHealthy = false;
            return false;
        }

        try
        {
            var dataValue = _session.ReadValue(VariableIds.Server_ServerStatus_State);

            var isHealthy = dataValue is not null &&
                            StatusCode.IsGood(dataValue.StatusCode) &&
                            dataValue.Value is not null;

            _isSessionHealthy = isHealthy;

            if (!isHealthy)
            {
                _logger.LogWarning(
                    "OPC UA health check failed. StatusCode: {StatusCode}",
                    dataValue?.StatusCode);
            }

            return isHealthy;
        }
        catch (Exception ex)
        {
            _isSessionHealthy = false;

            _logger.LogWarning(
                ex,
                "OPC UA health check threw an exception. Session will be treated as unhealthy.");

            return false;
        }
    }

    public async Task<TagReading?> ReadTagAsync(string tagName, CancellationToken cancellationToken)
    {
        await EnsureConnectedAsync(cancellationToken);

        try
        {
            var nodeId = NodeId.Parse(tagName);
            var dataValue = _session!.ReadValue(nodeId);

            var reading = new TagReading
            {
                TagName = tagName,
                Value = dataValue.Value?.ToString() ?? "null",
                Timestamp = NormalizeToUtc(dataValue.SourceTimestamp, dataValue.ServerTimestamp),
                Quality = StatusCode.IsGood(dataValue.StatusCode)
                    ? "Good"
                    : dataValue.StatusCode.ToString(),
                Source = "OPC UA"
            };

            return reading;
        }
        catch (Exception ex)
        {
            _isSessionHealthy = false;
            _logger.LogWarning(ex, "Failed to read OPC UA tag '{TagName}'", tagName);
            return null;
        }
    }

    public async Task BrowseRootAsync(CancellationToken cancellationToken)
    {
        await EnsureConnectedAsync(cancellationToken);

        Console.WriteLine("===== OPC UA BROWSE START =====");
        BrowseNode(ObjectIds.ObjectsFolder, 0);
        Console.WriteLine("===== OPC UA BROWSE END =====");
    }

    public async Task SearchAsync(string searchText, CancellationToken cancellationToken)
    {
        await EnsureConnectedAsync(cancellationToken);

        Console.WriteLine($"===== OPC UA SEARCH START: {searchText} =====");
        SearchNode(ObjectIds.ObjectsFolder, searchText, 0);
        Console.WriteLine($"===== OPC UA SEARCH END: {searchText} =====");
    }

    public async Task BrowseNodeAsync(string nodeIdText, CancellationToken cancellationToken)
    {
        await EnsureConnectedAsync(cancellationToken);

        var nodeId = NodeId.Parse(nodeIdText);

        Console.WriteLine($"===== OPC UA BROWSE NODE START: {nodeIdText} =====");
        BrowseNode(nodeId, 0);
        Console.WriteLine($"===== OPC UA BROWSE NODE END: {nodeIdText} =====");
    }

    public Task<DiscoveredOpcUaSection?> DiscoverSectionAsync(
        string sectionNodeId,
        CancellationToken cancellationToken)
    {
        if (_session is null || !_session.Connected)
        {
            throw new InvalidOperationException("OPC UA session is not connected.");
        }

        var rootNodeId = NodeId.Parse(sectionNodeId);

        var rootReferences = BrowseAll(rootNodeId);
        var rootDisplayName = GetNodeDisplayName(rootNodeId);

        var section = new DiscoveredOpcUaSection
        {
            Name = rootDisplayName,
            DisplayName = rootDisplayName,
            NodeId = sectionNodeId,
            ChildCount = rootReferences.Count
        };

        foreach (var reference in rootReferences)
        {
            var childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, _session.NamespaceUris);

            if (childNodeId is null)
            {
                continue;
            }

            var childReferences = BrowseAll(childNodeId);

            var valueNode = childReferences.FirstOrDefault(node =>
                string.Equals(node.DisplayName.Text, "valore attuale", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(node.BrowseName.Name, "valore attuale", StringComparison.OrdinalIgnoreCase));

            if (valueNode is null)
            {
                continue;
            }

            section.Tags.Add(new DiscoveredOpcUaTag
            {
                TagName = reference.DisplayName.Text ?? reference.BrowseName.Name ?? "Unnamed",
                DisplayName = reference.DisplayName.Text ?? reference.BrowseName.Name ?? "Unnamed",
                NodeId = valueNode.NodeId.ToString(),
                DataType = "Real"
            });
        }

        return Task.FromResult<DiscoveredOpcUaSection?>(section);
    }

    public async Task AddTagSubscriptionAsync(
        string tagNodeId,
        Action<TagReading> onValueChanged,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureConnectedAsync(cancellationToken);

        if (_subscription is null)
        {
            _subscription = new Subscription(_session!.DefaultSubscription)
            {
                DisplayName = "EnabledTagsSubscription",
                PublishingInterval = 1000,
                KeepAliveCount = 10,
                LifetimeCount = 20,
                PublishingEnabled = true
            };

            _session.AddSubscription(_subscription);
            _subscription.Create();

            _logger.LogInformation("Created shared OPC UA subscription.");
        }

        if (_monitoredItems.ContainsKey(tagNodeId))
        {
            _logger.LogInformation(
                "Subscription already exists for tag: {TagNodeId}",
                tagNodeId);

            return;
        }

        var nodeId = NodeId.Parse(tagNodeId);

        var monitoredItem = new MonitoredItem(_subscription.DefaultItem)
        {
            DisplayName = tagNodeId,
            StartNodeId = nodeId,
            AttributeId = Attributes.Value,
            SamplingInterval = 1000,
            QueueSize = 100,
            DiscardOldest = true
        };

        monitoredItem.Notification += (_, _) =>
        {
            try
            {
                foreach (var value in monitoredItem.DequeueValues())
                {
                    var reading = new TagReading
                    {
                        TagName = tagNodeId,
                        Value = value.Value?.ToString() ?? "null",
                        Timestamp = DateTime.UtcNow,
                        Quality = StatusCode.IsGood(value.StatusCode)
                            ? "Good"
                            : value.StatusCode.ToString(),
                        Source = "OPC UA Subscription"
                    };

                    _logger.LogInformation(
                        "SUBSCRIPTION update -> Tag: {TagName}, Value: {Value}, Timestamp: {Timestamp:O}",
                        reading.TagName,
                        reading.Value,
                        reading.Timestamp);

                    onValueChanged(reading);
                }
            }
            catch (Exception ex)
            {
                _isSessionHealthy = false;
                _logger.LogError(
                    ex,
                    "Error while handling OPC UA subscription notification for tag: {TagNodeId}",
                    tagNodeId);
            }
        };

        _subscription.AddItem(monitoredItem);
        _subscription.ApplyChanges();

        _monitoredItems[tagNodeId] = monitoredItem;
        _subscriptionCallbacks[tagNodeId] = onValueChanged;

        _logger.LogInformation(
            "Started OPC UA monitored item for tag: {TagNodeId}",
            tagNodeId);
    }

    public Task RemoveTagSubscriptionAsync(
        string tagNodeId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            if (_subscription is null)
            {
                return Task.CompletedTask;
            }

            if (!_monitoredItems.TryGetValue(tagNodeId, out var monitoredItem))
            {
                _logger.LogInformation(
                    "No OPC UA monitored item found to remove for tag: {TagNodeId}",
                    tagNodeId);

                return Task.CompletedTask;
            }

            _subscription.RemoveItem(monitoredItem);
            _subscription.ApplyChanges();

            _monitoredItems.Remove(tagNodeId);
            _subscriptionCallbacks.Remove(tagNodeId);

            _logger.LogInformation(
                "Removed OPC UA monitored item for tag: {TagNodeId}",
                tagNodeId);

            if (_monitoredItems.Count == 0)
            {
                _subscription.Delete(true);
                _session?.RemoveSubscription(_subscription);
                _subscription.Dispose();
                _subscription = null;

                _logger.LogInformation(
                    "Removed last monitored item and disposed shared OPC UA subscription.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Error while removing OPC UA monitored item for tag: {TagNodeId}",
                tagNodeId);
        }

        return Task.CompletedTask;
    }

    public IReadOnlyCollection<string> GetSubscribedTagNodeIds()
    {
        return _monitoredItems.Keys.ToList().AsReadOnly();
    }

    public Task StopSubscriptionAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (_subscription is not null)
            {
                try
                {
                    foreach (var monitoredItem in _monitoredItems.Values)
                    {
                        _subscription.RemoveItem(monitoredItem);
                    }

                    _subscription.ApplyChanges();
                }
                catch (ObjectDisposedException ex)
                {
                    _logger.LogWarning(ex, "OPC UA subscription was already disposed during stop.");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error while removing OPC UA monitored items during stop.");
                }

                try
                {
                    _subscription.Delete(true);
                }
                catch (ObjectDisposedException ex)
                {
                    _logger.LogWarning(ex, "OPC UA subscription was already disposed before delete.");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error while deleting OPC UA subscription.");
                }

                try
                {
                    _session?.RemoveSubscription(_subscription);
                }
                catch (ObjectDisposedException ex)
                {
                    _logger.LogWarning(ex, "OPC UA session was already disposed before removing subscription.");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error while removing OPC UA subscription from session.");
                }

                try
                {
                    _subscription.Dispose();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error while disposing OPC UA subscription.");
                }

                _subscription = null;
            }

            _monitoredItems.Clear();
            _subscriptionCallbacks.Clear();
            _isSessionHealthy = false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unexpected error while stopping OPC UA subscription.");
        }

        return Task.CompletedTask;
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        var isHealthy = await CheckConnectionHealthAsync(cancellationToken);

        if (isHealthy)
        {
            return;
        }

        _logger.LogWarning("OPC UA session is disconnected or unhealthy. Reconnecting...");

        await ConnectAsync(cancellationToken);

        var restoredHealthy = await CheckConnectionHealthAsync(cancellationToken);

        if (!restoredHealthy)
        {
            throw new InvalidOperationException("OPC UA reconnect completed but health check is still failing.");
        }

        _logger.LogInformation("OPC UA reconnect completed successfully.");
    }

    private async Task RestoreSubscriptionsAsync(CancellationToken cancellationToken)
    {
        if (!(_session is { Connected: true }))
        {
            throw new InvalidOperationException(
                "Cannot restore OPC UA subscriptions because session is not connected.");
        }

        var savedCallbacks = _subscriptionCallbacks.ToDictionary(
            entry => entry.Key,
            entry => entry.Value,
            StringComparer.Ordinal);

        _monitoredItems.Clear();

        if (_subscription is not null)
        {
            try
            {
                _subscription.Delete(true);
                _session.RemoveSubscription(_subscription);
                _subscription.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error while disposing old OPC UA subscription during restore.");
            }

            _subscription = null;
        }

        foreach (var entry in savedCallbacks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await AddTagSubscriptionAsync(
                entry.Key,
                entry.Value,
                cancellationToken);
        }

        _logger.LogInformation(
            "Restored OPC UA monitored items after reconnect. Count: {Count}",
            savedCallbacks.Count);
    }

    private void OnSessionKeepAlive(ISession session, KeepAliveEventArgs e)
    {
        if (ServiceResult.IsGood(e.Status))
        {
            if (!_isSessionHealthy)
            {
                _logger.LogInformation("OPC UA keepalive reported healthy session again.");
            }

            _isSessionHealthy = true;
            return;
        }

        if (_isSessionHealthy)
        {
            _logger.LogWarning(
                "OPC UA keepalive reported unhealthy session. Status: {Status}",
                e.Status);
        }

        _isSessionHealthy = false;
    }

    private async Task DisposeSessionAsync()
    {
        if (_session is null)
        {
            return;
        }

        try
        {
            _session.KeepAlive -= OnSessionKeepAlive;
        }
        catch
        {
        }

        try
        {
            _session.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error while disposing OPC UA session.");
        }

        _session = null;
        _isSessionHealthy = false;

        await Task.CompletedTask;
    }

    private async Task DiscoverChildrenRecursiveAsync(
     Session session,
     NodeId parentNodeId,
     DiscoveredOpcUaNode parentNode,
     int currentDepth,
     int maxDepth,
     CancellationToken cancellationToken,
     HashSet<string>? visitedNodeIds = null)
    {
        visitedNodeIds ??= new HashSet<string>(StringComparer.Ordinal);

        var parentNodeKey = parentNodeId.ToString();

        if (!visitedNodeIds.Add(parentNodeKey))
        {
            _logger.LogWarning(
                "Skipping already visited node {NodeId} at depth {Depth}.",
                parentNodeKey,
                currentDepth);

            return;
        }

        if (currentDepth >= maxDepth)
        {
            _logger.LogInformation(
                "Max depth reached for node {NodeId} at depth {Depth}.",
                parentNodeKey,
                currentDepth);

            return;
        }

        try
        {
            _logger.LogInformation(
                "Browsing children for node {NodeId} at depth {Depth}.",
                parentNodeKey,
                currentDepth);

            var references = BrowseNode(session, parentNodeId);

            _logger.LogInformation(
                "Browse returned {Count} references for node {NodeId} at depth {Depth}.",
                references.Count,
                parentNodeKey,
                currentDepth);

            foreach (var reference in references)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, session.NamespaceUris);

                if (childNodeId is null)
                {
                    _logger.LogWarning(
                        "Skipping child with null NodeId under parent {ParentNodeId}.",
                        parentNodeKey);

                    continue;
                }

                var childNodeKey = childNodeId.ToString();

                _logger.LogInformation(
                    "Building discovered node for child {ChildNodeId} under parent {ParentNodeId} at depth {Depth}.",
                    childNodeKey,
                    parentNodeKey,
                    currentDepth + 1);

                DiscoveredOpcUaNode child;

                try
                {
                    child = BuildDiscoveredNode(session, childNodeId, currentDepth + 1);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "BuildDiscoveredNode failed for child {ChildNodeId} under parent {ParentNodeId}.",
                        childNodeKey,
                        parentNodeKey);

                    continue;
                }

                parentNode.Children.Add(child);

                await DiscoverChildrenRecursiveAsync(
                    session,
                    childNodeId,
                    child,
                    currentDepth + 1,
                    maxDepth,
                    cancellationToken,
                    visitedNodeIds);
            }

            _logger.LogInformation(
                "Completed browsing children for node {NodeId} at depth {Depth}.",
                parentNodeKey,
                currentDepth);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "DiscoverChildrenRecursiveAsync failed for node {NodeId} at depth {Depth}.",
                parentNodeKey,
                currentDepth);

            throw;
        }
    }

    private List<ReferenceDescription> BrowseNode(Session session, NodeId nodeId)
    {
        var results = new List<ReferenceDescription>();

        session.Browse(
            null,
            null,
            nodeId,
            0u,
            BrowseDirection.Forward,
            ReferenceTypeIds.HierarchicalReferences,
            true,
            (uint)(NodeClass.Object | NodeClass.Variable),
            out var continuationPoint,
            out var references);

        if (references is not null)
        {
            results.AddRange(references);
        }

        while (continuationPoint is not null && continuationPoint.Length > 0)
        {
            session.BrowseNext(
                null,
                false,
                continuationPoint,
                out continuationPoint,
                out var nextReferences);

            if (nextReferences is not null)
            {
                results.AddRange(nextReferences);
            }
        }

        return results;
    }

    private List<ReferenceDescription> BrowseAll(NodeId nodeId)
    {
        if (_session is null || !_session.Connected)
        {
            throw new InvalidOperationException("OPC UA session is not connected.");
        }

        var results = new List<ReferenceDescription>();

        _session.Browse(
            null,
            null,
            nodeId,
            0u,
            BrowseDirection.Forward,
            ReferenceTypeIds.HierarchicalReferences,
            true,
            (uint)(NodeClass.Object | NodeClass.Variable),
            out var continuationPoint,
            out var references);

        results.AddRange(references);

        while (continuationPoint != null && continuationPoint.Length > 0)
        {
            _session.BrowseNext(
                null,
                false,
                continuationPoint,
                out continuationPoint,
                out var nextReferences);

            results.AddRange(nextReferences);
        }

        return results;
    }

    private string GetNodeDisplayName(NodeId nodeId)
    {
        if (_session is null || !_session.Connected)
        {
            throw new InvalidOperationException("OPC UA session is not connected.");
        }

        var node = _session.ReadNode(nodeId);
        return node?.DisplayName?.Text ?? nodeId.ToString();
    }

    private void SearchNode(NodeId nodeId, string searchText, int level = 0)
    {
        if (_session is null || !_session.Connected)
        {
            throw new InvalidOperationException("OPC UA session is not connected.");
        }

        var references = BrowseAll(nodeId);

        foreach (var reference in references)
        {
            var displayName = reference.DisplayName.Text ?? string.Empty;
            var browseName = reference.BrowseName.Name ?? string.Empty;

            if (displayName.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                browseName.Contains(searchText, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine(
                    $"MATCH -> DisplayName: {displayName} | BrowseName: {browseName} | NodeId: {reference.NodeId}");
            }

            try
            {
                var childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, _session.NamespaceUris);

                if (childNodeId != null && level < 8)
                {
                    SearchNode(childNodeId, searchText, level + 1);
                }
            }
            catch
            {
            }
        }
    }

    private void BrowseNode(NodeId nodeId, int level = 0)
    {
        if (_session is null || !_session.Connected)
        {
            throw new InvalidOperationException("OPC UA session is not connected.");
        }

        var references = BrowseAll(nodeId);

        foreach (var reference in references)
        {
            var indent = new string(' ', level * 2);

            Console.WriteLine(
                $"{indent}- DisplayName: {reference.DisplayName.Text} | BrowseName: {reference.BrowseName.Name} | NodeId: {reference.NodeId}");

            try
            {
                var childNodeId = ExpandedNodeId.ToNodeId(reference.NodeId, _session.NamespaceUris);

                if (childNodeId != null && level < 6)
                {
                    BrowseNode(childNodeId, level + 1);
                }
            }
            catch
            {
            }
        }
    }

    private DiscoveredOpcUaNode BuildDiscoveredNode(Session session, NodeId nodeId, int depth)
    {
        var displayName = nodeId.ToString();
        string? browseName = null;
        string? nodeClass = null;
        string? dataType = null;

        try
        {
            var node = session.ReadNode(nodeId);

            if (node is not null)
            {
                displayName = node.DisplayName?.Text ?? displayName;
                browseName = node.BrowseName?.Name;
                nodeClass = node.NodeClass.ToString();

                if (node is VariableNode variableNode && variableNode.DataType is not null)
                {
                    dataType = variableNode.DataType.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to read node metadata for {NodeId}", nodeId);
        }

        return new DiscoveredOpcUaNode
        {
            NodeId = nodeId.ToString(),
            BrowseName = browseName,
            DisplayName = displayName,
            NodeClass = nodeClass,
            Depth = depth,
            Kind = ClassifyNodeKind(displayName, browseName, nodeClass, depth),
            DataType = dataType,
            IsSelectable = IsSelectableNode(displayName, browseName, nodeClass, depth),
            IsEnabled = false
        };
    }

    private static DateTime NormalizeToUtc(DateTime sourceTimestamp, DateTime serverTimestamp)
    {
        var rawTimestamp = sourceTimestamp != DateTime.MinValue
            ? sourceTimestamp
            : serverTimestamp;

        if (rawTimestamp == DateTime.MinValue)
        {
            return DateTime.UtcNow;
        }

        if (rawTimestamp.Kind == DateTimeKind.Utc)
        {
            return rawTimestamp;
        }

        if (rawTimestamp.Kind == DateTimeKind.Local)
        {
            return rawTimestamp.ToUniversalTime();
        }

        var assumedLocal = DateTime.SpecifyKind(rawTimestamp, DateTimeKind.Local);
        return assumedLocal.ToUniversalTime();
    }

    private string ClassifyNodeKind(string displayName, string? browseName, string? nodeClass, int depth)
    {
        var display = displayName.ToLowerInvariant();
        var browse = browseName?.ToLowerInvariant() ?? string.Empty;

        if (depth == 0)
        {
            return "project_root";
        }

        if (display.Contains("icon") || browse.Contains("icon"))
        {
            return "metadata";
        }

        if (depth == 1 && nodeClass?.Equals("Object", StringComparison.OrdinalIgnoreCase) == true)
        {
            return "section_candidate";
        }

        if (nodeClass?.Equals("Object", StringComparison.OrdinalIgnoreCase) == true)
        {
            return "tag_object";
        }

        if (nodeClass?.Equals("Variable", StringComparison.OrdinalIgnoreCase) == true)
        {
            return "tag_field";
        }

        return "unknown";
    }

    private bool IsSelectableNode(string displayName, string? browseName, string? nodeClass, int depth)
    {
        var display = displayName.ToLowerInvariant();
        var browse = browseName?.ToLowerInvariant() ?? string.Empty;

        if (display.Contains("icon") || browse.Contains("icon"))
        {
            return false;
        }

        return nodeClass?.Equals("Object", StringComparison.OrdinalIgnoreCase) == true;
    }
}