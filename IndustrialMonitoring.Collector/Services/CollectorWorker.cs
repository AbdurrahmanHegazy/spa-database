using IndustrialMonitoring.Collector.Configurations;
using IndustrialMonitoring.Collector.OpcUa;
using IndustrialMonitoring.Shared.Models;
using Microsoft.Extensions.Options;

namespace IndustrialMonitoring.Collector.Services;

public class CollectorWorker : BackgroundService
{
    private readonly ILogger<CollectorWorker> _logger;
    private readonly IOpcUaClient _opcUaClient;
    private readonly IMqttPublisherService _mqttPublisherService;
    private readonly EnabledTagsProvider _enabledTagsProvider;
    private readonly CollectorSettings _collectorSettings;

    public CollectorWorker(
        ILogger<CollectorWorker> logger,
        IOpcUaClient opcUaClient,
        IMqttPublisherService mqttPublisherService,
        EnabledTagsProvider enabledTagsProvider,
        IOptions<CollectorSettings> collectorOptions)
    {
        _logger = logger;
        _opcUaClient = opcUaClient;
        _mqttPublisherService = mqttPublisherService;
        _enabledTagsProvider = enabledTagsProvider;
        _collectorSettings = collectorOptions.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_collectorSettings.RunSampling)
        {
            _logger.LogInformation("Sampling worker disabled by configuration.");
            return;
        }

        _logger.LogInformation("Dynamic subscription worker started.");

        var subscriptionCallback = CreateSubscriptionCallback(stoppingToken);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                stoppingToken.ThrowIfCancellationRequested();

                var isHealthy = await _opcUaClient.CheckConnectionHealthAsync(stoppingToken);

                if (!isHealthy)
                {
                    _logger.LogWarning("OPC UA health check failed in worker loop. Reconnect will be attempted.");
                    await _opcUaClient.ConnectAsync(stoppingToken);
                }

                var enabledTagNodeIds =
                    await _enabledTagsProvider.GetEnabledTagNodeIdsAsync(stoppingToken);

                var subscribedTagNodeIds = _opcUaClient.GetSubscribedTagNodeIds();

                var enabledSet = enabledTagNodeIds.ToHashSet(StringComparer.Ordinal);
                var subscribedSet = subscribedTagNodeIds.ToHashSet(StringComparer.Ordinal);

                var tagsToAdd = enabledSet.Except(subscribedSet).ToList();
                var tagsToRemove = subscribedSet.Except(enabledSet).ToList();

                if (tagsToAdd.Count > 0 || tagsToRemove.Count > 0)
                {
                    _logger.LogInformation(
                        "Subscription reconciliation -> Enabled: {EnabledCount}, Subscribed: {SubscribedCount}, ToAdd: {ToAddCount}, ToRemove: {ToRemoveCount}",
                        enabledSet.Count,
                        subscribedSet.Count,
                        tagsToAdd.Count,
                        tagsToRemove.Count);
                }

                foreach (var tagNodeId in tagsToAdd)
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    _logger.LogInformation(
                        "Adding subscription for enabled tag: {TagNodeId}",
                        tagNodeId);

                    await _opcUaClient.AddTagSubscriptionAsync(
                        tagNodeId,
                        subscriptionCallback,
                        stoppingToken);
                }

                foreach (var tagNodeId in tagsToRemove)
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    _logger.LogInformation(
                        "Removing subscription for disabled tag: {TagNodeId}",
                        tagNodeId);

                    await _opcUaClient.RemoveTagSubscriptionAsync(
                        tagNodeId,
                        stoppingToken);
                }

                await Task.Delay(
                    TimeSpan.FromSeconds(_collectorSettings.ReadIntervalSeconds),
                    stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Dynamic subscription worker cancellation requested.");
        }
        finally
        {
            await _opcUaClient.StopSubscriptionAsync(stoppingToken);
            _logger.LogInformation("Dynamic subscription worker stopped.");
        }
    }

    private Action<TagReading> CreateSubscriptionCallback(CancellationToken stoppingToken)
    {
        return reading =>
        {
            _logger.LogInformation(
                "Subscription callback -> Tag: {TagName}, Value: {Value}, Timestamp: {Timestamp:O}, Quality: {Quality}, Source: {Source}",
                reading.TagName,
                reading.Value,
                reading.Timestamp,
                reading.Quality,
                reading.Source);

            _ = Task.Run(
                async () =>
                {
                    try
                    {
                        await _mqttPublisherService.PublishAsync(reading, stoppingToken);

                        _logger.LogInformation(
                            "MQTT publish completed -> Tag: {TagName}, Value: {Value}, Timestamp: {Timestamp:O}",
                            reading.TagName,
                            reading.Value,
                            reading.Timestamp);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "MQTT publish failed -> Tag: {TagName}, Value: {Value}, Timestamp: {Timestamp:O}",
                            reading.TagName,
                            reading.Value,
                            reading.Timestamp);
                    }
                },
                stoppingToken);
        };
    }
}