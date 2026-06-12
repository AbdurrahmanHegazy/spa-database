using IndustrialMonitoring.StorageConsumer.Configurations;
using IndustrialMonitoring.StorageConsumer.Repositories.Implementations;
using IndustrialMonitoring.StorageConsumer.Repositories.Interfaces;
using IndustrialMonitoring.StorageConsumer.Services;
using IndustrialMonitoring.StorageConsumer.Services.Interfaces;
using IndustrialMonitoring.StorageConsumer.Storage.Implementations;
using IndustrialMonitoring.StorageConsumer.Storage.Interfaces;
using StackExchange.Redis;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<DatabaseSettings>(
    builder.Configuration.GetSection("Database"));

builder.Services.Configure<MqttSettings>(
    builder.Configuration.GetSection("Mqtt"));

builder.Services.Configure<RedisSettings>(
    builder.Configuration.GetSection("Redis"));

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var redisSettings = sp
        .GetRequiredService<Microsoft.Extensions.Options.IOptions<RedisSettings>>()
        .Value;

    return ConnectionMultiplexer.Connect(redisSettings.ConnectionString);
});

builder.Services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
builder.Services.AddSingleton<IReadingRepository, TimescaleRepository>();
builder.Services.AddSingleton<IRedisRepository, RedisRepository>();
builder.Services.AddSingleton<IMqttSubscriberService, MqttSubscriberService>();

builder.Services.AddHostedService<StorageConsumerWorker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
    await initializer.InitializeAsync(CancellationToken.None);
}

await host.RunAsync();