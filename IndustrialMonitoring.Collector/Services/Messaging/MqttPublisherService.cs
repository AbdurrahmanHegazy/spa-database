using System.Text;
using System.Text.Json;
using IndustrialMonitoring.Collector.Configurations;
using IndustrialMonitoring.Collector.Services.Interfaces;
using IndustrialMonitoring.Shared.Models;
using Microsoft.Extensions.Options;
using MQTTnet;

namespace IndustrialMonitoring.Collector.Services.Messaging;

public class MqttPublisherService : IMqttPublisherService
{
    private readonly MqttSettings _mqttSettings;
    private readonly ILogger<MqttPublisherService> _logger;
    private readonly IMqttClient _client;
    private readonly MqttClientOptions _clientOptions;
    private readonly SemaphoreSlim _publishLock = new(1, 1);

    public MqttPublisherService(
        IOptions<MqttSettings> mqttOptions,
        ILogger<MqttPublisherService> logger)
    {
        _mqttSettings = mqttOptions.Value;
        _logger = logger;

        var factory = new MqttClientFactory();
        _client = factory.CreateMqttClient();

        _clientOptions = new MqttClientOptionsBuilder()
            .WithTcpServer(_mqttSettings.BrokerHost, _mqttSettings.BrokerPort)
            .WithClientId(_mqttSettings.ClientId)
            .Build();
    }

    public async Task PublishAsync(TagReading reading, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await _publishLock.WaitAsync(cancellationToken);

        try
        {
            if (!_client.IsConnected)
            {
                await _client.ConnectAsync(_clientOptions, cancellationToken);

                _logger.LogInformation(
                    "Connected MQTT publisher client to broker at {Host}:{Port}",
                    _mqttSettings.BrokerHost,
                    _mqttSettings.BrokerPort);
            }

            string payload = JsonSerializer.Serialize(reading);

            var message = new MqttApplicationMessageBuilder()
                .WithTopic(_mqttSettings.Topic)
                .WithPayload(Encoding.UTF8.GetBytes(payload))
                .Build();

            await _client.PublishAsync(message, cancellationToken);

            _logger.LogInformation(
                "Published MQTT message for tag {TagName} to topic {Topic}",
                reading.TagName,
                _mqttSettings.Topic);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish MQTT message for tag {TagName}",
                reading.TagName);

            throw;
        }
        finally
        {
            _publishLock.Release();
        }
    }
}