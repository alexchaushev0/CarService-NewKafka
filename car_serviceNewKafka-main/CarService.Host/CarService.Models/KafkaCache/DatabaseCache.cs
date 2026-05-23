using CarService.Models.Dto;

public class DatabaseCache
{
    private readonly Dictionary<Guid, Car> _cache = new();
    private readonly object _lock = new();

    public void Add(Car car)
    {
        lock (_lock) _cache[car.Id] = car;
    }

    public Car? Find(Guid id)
    {
        lock (_lock) return _cache.TryGetValue(id, out var car) ? car : null;
    }

    public IReadOnlyCollection<Car> GetAll()
    {
        lock (_lock) return _cache.Values.ToList();
    }
}