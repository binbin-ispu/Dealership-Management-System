using DomainModel.Entities;

namespace Interfaces.Repository;

public interface IRepository<T> where T : class
{
    IQueryable<T> All { get; }
    T Get(int id);
    void Add(T item);
    void Update(T item);
    void Remove(T item);
}

public interface ICarRepository : IRepository<Car>
{
    IQueryable<Car> Catalog { get; }
    bool TryMarkSold(int carId);
}

public interface IOrderRepository : IRepository<Order>
{
    IQueryable<Order> History { get; }
}
