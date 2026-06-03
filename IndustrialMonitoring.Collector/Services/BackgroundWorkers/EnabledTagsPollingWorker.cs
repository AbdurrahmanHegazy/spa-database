using IndustrialMonitoring.Collector.Configurations;
using IndustrialMonitoring.Collector.OpcUa.Interfaces;
using IndustrialMonitoring.Collector.Services.Interfaces;
using IndustrialMonitoring.Collector.Services.Providers;
using IndustrialMonitoring.Shared.Models;
using Microsoft.Extensions.Options;

namespace IndustrialMonitoring.Collector.Services.BackgroundWorkers;

public class EnabledTagsPollingWorker : BackgroundService
{
    private readonly ILogger<EnabledTagsPollingWorker> _logger;
    private readonly IOpcUaClient _opcUaClient;
    private readonly IMqttPublisherService _mqttPublisherService;
    private readonly EnabledTagsProvider _enabledTagsProvider;
    private readonly CollectorSettings _collectorSettings;

    public EnabledTagsPollingWorker(
        ILogger<EnabledTagsPollingWorker> logger,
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
            _logger.LogInformation("Enabled tags polling worker disabled by configuration.");
            return;
        }

        _logger.LogInformation(
            "Enabled tags polling worker started with interval {Seconds} second(s).",
            _collectorSettings.PollingIntervalSeconds);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    var enabledTagNodeIds =
                        await _enabledTagsProvider.GetEnabledTagNodeIdsAsync(stoppingToken);

                    _logger.LogInformation(
                        "Polling cycle started. Enabled tags count: {Count}",
                        enabledTagNodeIds.Count);

                    foreach (var tagNodeId in enabledTagNodeIds)
                    {
                        stoppingToken.ThrowIfCancellationRequested();

                        var reading = await _opcUaClient.ReadTagAsync(tagNodeId, stoppingToken);

                        if (reading is null)
                        {
                            _logger.LogWarning(
                                "Polling read returned no value for tag: {TagNodeId}",
                                tagNodeId);

                            continue;
                        }

                        reading.Source = "OPC UA Polling";

                        await _mqttPublisherService.PublishAsync(reading, stoppingToken);

                        _logger.LogInformation(
                            "Polling publish completed -> Tag: {TagName}, Value: {Value}, Timestamp: {Timestamp:O}",
                            reading.TagName,
                            reading.Value,
                            reading.Timestamp);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error during enabled tags polling cycle.");
                }

                await Task.Delay(
                    TimeSpan.FromSeconds(_collectorSettings.PollingIntervalSeconds),
                    stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Enabled tags polling worker cancellation requested.");
        }
        finally
        {
            _logger.LogInformation("Enabled tags polling worker stopped.");
        }
    }
}