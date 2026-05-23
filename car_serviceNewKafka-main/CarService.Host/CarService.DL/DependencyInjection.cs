using CarService.DL.DbCacheReader;
using CarService.DL.Infrastructure.HostedServices;
using CarService.DL.Interfaces;
using CarService.DL.Kafka;
using CarService.DL.Repositories;
using CarService.Models.Configurations;
using CarService.Models.Dto;
using CarService.Models.Responses;
using CarService3.DL.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace CarService.DL
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddDataLayer(this IServiceCollection services, IConfiguration configs)
        {
            BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

            services
                .AddHostedService<BackgroundWorker>()
                .AddHostedService<HostedWorker>()
                .AddConfigurations(configs)
                .AddSingleton<ICarRepository, CarMongoRepository>()  // removed duplicate CarLocalRepository
                .AddSingleton<ICustomerRepository, CustomerMongoRepository>();

            return services;
        }

        private static IServiceCollection AddConfigurations(this IServiceCollection services, IConfiguration configs)
        {
            services.Configure<MongoDbConfiguration>(configs.GetSection(nameof(MongoDbConfiguration)));

            var kafkaSettings = configs.GetSection(nameof(KafkaSettings)).Get<KafkaSettings>()
                ?? throw new InvalidOperationException("KafkaSettings missing from appsettings.json");

            services.AddSingleton(kafkaSettings);

            // existing SellCarResult producer
            services.AddSingleton(sp => new GenericKafkaProducer<string, SellCarResult>(kafkaSettings));

            // new Car cache producer — separate topic
            var cacheKafkaSettings = new KafkaSettings
            {
                BootstrapServers = kafkaSettings.BootstrapServers,
                SaslUsername = kafkaSettings.SaslUsername,
                SaslPassword = kafkaSettings.SaslPassword,
                Topic = configs["DbCacheReader:Topic"] ?? "cars-cache",
                GroupId = kafkaSettings.GroupId
            };
            services.AddSingleton(sp => new GenericKafkaProducer<string, Car>(cacheKafkaSettings));

            services.AddHostedService<KafkaConsumerWorker>();

            // Singleton (not Scoped) — hosted services can't use Scoped dependencies
            services.AddSingleton<IDbCacheReaderService, DbCacheReaderService>();
            services.AddHostedService<DbCacheReaderBackgroundWorker>();
            services.Configure<KafkaSettings>(configs.GetSection("KafkaSettings"));
          
            return services;
        }
    }
}