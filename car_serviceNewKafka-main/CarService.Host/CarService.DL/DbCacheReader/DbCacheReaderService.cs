using CarService.DL.Kafka;
using CarService.DL.Interfaces;
using CarService.Models.Dto;

namespace CarService.DL.DbCacheReader
{
    public class DbCacheReaderService : IDbCacheReaderService
    {
        private readonly ICarRepository _carRepo;
        private readonly GenericKafkaProducer<string, Car> _producer;

        public DbCacheReaderService(
            ICarRepository carRepo,
            GenericKafkaProducer<string, Car> producer)
        {
            _carRepo = carRepo;
            _producer = producer;
        }

        public async Task ReadAndPublishAsync(CancellationToken cancellationToken)
        {
            var cars = await _carRepo.GetAllCarsAsync();
            foreach (var car in cars)
                await _producer.ProduceAsync(car.Id.ToString(), car);
        }
    }
}