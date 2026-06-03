using IndustrialMonitoring.Collector.Configurations;
using IndustrialMonitoring.Collector.OpcUa.Interfaces;
using IndustrialMonitoring.Collector.Services.Interfaces;
using IndustrialMonitoring.Collector.Services.Providers;
using IndustrialMonitoring.Shared.Models;
using Microsoft.Extensions.Options;

namespace IndustrialMonitoring.Collector.Services.BackgroundWorkers;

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
        var consecutiveFailureCount = 0;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var cycleSucceeded = false;

                try
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    var isHealthy = await _opcUaClient.CheckConnectionHealthAsync(stoppingToken);

                    if (!isHealthy)
                    {
                        _logger.LogWarning(
                            "OPC UA health check failed in worker loop. Reconnect will be attempted.");

                        await _opcUaClient.ConnectAsync(stoppingToken);
                    }

                    var enabledTagNodeIds =
                        await _enabledTagsProvider.GetEnabledTagNodeIdsAsync(stoppingToken);

                    var subscribedTagNodeIds = _opcUaClient.GetSubscribedTagNodeIds();

                    var enabledSet = enabledTagNodeIds.ToHashSet(StringComparer.Ordinal);
                    var subscribedSet = subscribedTagNodeIds.ToHashSet(StringComparer.Ordinal);

                    var tagsToAdd = enabledSet.Except(subscribedSet).ToList();
                    var tagsToRemove = subscribedSet.Except(enabledSet).ToList();

                    _logger.LogInformation(
                        "Subscription cycle snapshot -> Enabled: {EnabledCount}, Subscribed: {SubscribedCount}, ToAdd: {ToAddCount}, ToRemove: {ToRemoveCount}",
                        enabledSet.Count,
                        subscribedSet.Count,
                        tagsToAdd.Count,
                        tagsToRemove.Count);

                    _logger.LogInformation(
                        "Enabled tags -> {EnabledTags}",
                        enabledSet.Count > 0
                            ? string.Join(" | ", enabledSet)
                            : "(none)");

                    _logger.LogInformation(
                        "Subscribed tags -> {SubscribedTags}",
                        subscribedSet.Count > 0
                            ? string.Join(" | ", subscribedSet)
                            : "(none)");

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

                    cycleSucceeded = true;

                    if (consecutiveFailureCount > 0)
                    {
                        _logger.LogInformation(
                            "Dynamic subscription worker recovered after {FailureCount} failed cycle(s).",
                            consecutiveFailureCount);
                    }

                    consecutiveFailureCount = 0;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    consecutiveFailureCount++;

                    _logger.LogError(
                        ex,
                        "Error in dynamic subscription worker loop. Consecutive failures: {FailureCount}. The worker will retry.",
                        consecutiveFailureCount);
                }

                var delaySeconds = CalculateDelaySeconds(
                    cycleSucceeded,
                    consecutiveFailureCount,
                    _collectorSettings.ReadIntervalSeconds);

                _logger.LogInformation(
                    "Dynamic subscription worker waiting {DelaySeconds} second(s) before next cycle.",
                    delaySeconds);

                await Task.Delay(
                    TimeSpan.FromSeconds(delaySeconds),
                    stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Dynamic subscription worker cancellation requested.");
        }
        finally
        {
            try
            {
                await _opcUaClient.StopSubscriptionAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Error while stopping OPC UA subscriptions during worker shutdown.");
            }

            _logger.LogInformation("Dynamic subscription worker stopped.");
        }
    }

    private static int CalculateDelaySeconds(
        bool cycleSucceeded,
        int consecutiveFailureCount,
        int normalDelaySeconds)
    {
        if (cycleSucceeded || consecutiveFailureCount <= 0)
        {
            return Math.Max(1, normalDelaySeconds);
        }

        var retryDelays = new[] { 2, 5, 10, 15, 20, 30 };
        var index = Math.Min(consecutiveFailureCount - 1, retryDelays.Length - 1);

        return retryDelays[index];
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