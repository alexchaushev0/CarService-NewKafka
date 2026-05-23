using CarService.BL.Interfaces;
using CarService.BL.Services;
using CarService.DL.Kafka;
using CarService.Models.KafkaCache;
using CarService3.BL.Interfaces;
using CarService3.BL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CarService.BL
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBusinessLayer(this IServiceCollection services)
        {
            services.AddSingleton<ICarCrudService, CarCrudService>();
            services.AddSingleton<ISellCar, SellCar>();
            services.AddSingleton<ICustomerCrudService, CustomerService>();
            services.AddSingleton<DatabaseCache>(); // shared in-memory store
            services.AddHostedService<KafkaCacheConsumer>();
            return services;
        }
    }
}