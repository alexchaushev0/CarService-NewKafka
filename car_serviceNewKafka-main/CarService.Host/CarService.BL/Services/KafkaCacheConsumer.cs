using CarService.DL.Kafka;
using CarService.Models.Dto;
using Confluent.Kafka;
using MessagePack;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CarService.Models.KafkaCache
{
    public class KafkaCacheConsumer : BackgroundService
    {
        private readonly IConsumer<Ignore, byte[]> _consumer;
        private readonly DatabaseCache _cache;
        private readonly ILogger<KafkaCacheConsumer> _logger;
        private readonly IDisposable _optionsChangeToken;

        public KafkaCacheConsumer(
            DatabaseCache cache,
            IOptionsMonitor<KafkaSettings> optionsMonitor,
            ILogger<KafkaCacheConsumer> logger)
        {
            _cache = cache;
            _logger = logger;
            var settings = optionsMonitor.CurrentValue;

            _logger.LogInformation($"Initializing KafkaCacheConsumer with broker: {settings.BootstrapServers}");

            var config = new ConsumerConfig
            {
                BootstrapServers = settings.BootstrapServers,
                SecurityProtocol = SecurityProtocol.SaslSsl,
                SaslMechanism = SaslMechanism.ScramSha256,
                SaslUsername = settings.SaslUsername,
                SaslPassword = settings.SaslPassword,
                EnableSslCertificateVerification = false,
                GroupId = "cars-cache-group",
                AutoOffsetReset = AutoOffsetReset.Earliest
            };

            _consumer = new ConsumerBuilder<Ignore, byte[]>(config).Build();
            _logger.LogInformation("KafkaCacheConsumer initialized successfully");

            _optionsChangeToken = optionsMonitor.OnChange((newSettings, name) =>
            {
                _logger.LogInformation("KafkaSettings changed");
            });
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Starting to subscribe to topic: cars-cache");
            _consumer.Subscribe("cars-cache");
            _logger.LogInformation("Subscribed to cars-cache topic");

            return Task.Run(() =>
            {
                try
                {
                    _logger.LogInformation("Consumer loop started, waiting for messages...");

                    while (!stoppingToken.IsCancellationRequested)
                    {
                        var result = _consumer.Consume(stoppingToken);

                        if (result?.Message?.Value != null && result.Message.Value.Length > 0)
                        {
                            _logger.LogInformation($"Message received: {result.Message.Value.Length} bytes");

                            try
                            {
                                var car = MessagePackSerializer.Deserialize<Car>(result.Message.Value);
                                if (car != null)
                                {
                                    _logger.LogInformation($"Car deserialized: {car.Id} - {car.Model}");
                                    _cache.Add(car);
                                    _logger.LogInformation($"Car added to cache");
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError($"Failed to deserialize car message: {ex.Message}");
                            }
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Consumer stopped");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Consumer error: {ex.Message}");
                }
            }, stoppingToken);
        }

        public override void Dispose()
        {
            _logger.LogInformation("Disposing KafkaCacheConsumer");
            _optionsChangeToken?.Dispose();
            _consumer?.Close();
            _consumer?.Dispose();
            base.Dispose();
        }
    }
}