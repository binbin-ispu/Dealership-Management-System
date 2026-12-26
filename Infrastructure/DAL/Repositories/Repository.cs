using DomainModel.Entities;
using Interfaces.Repository;
using Microsoft.EntityFrameworkCore;

namespace DAL.Repositories;

public class Repository<T>(DmsDbContext db) : IRepository<T> where T : class
{
    public IQueryable<T> All => db.Set<T>().AsNoTracking();

    public T Get(int id)
    {
        var entity = db.Find<T>(id) ?? throw new InvalidOperationException("Запись больше не существует.");
        db.Entry(entity).State = EntityState.Detached;
        return entity;
    }

    public void Add(T item) => db.Add(item);
    public void Update(T item) => db.Entry(item).State = EntityState.Modified;
    public void Remove(T item) => db.Entry(item).State = EntityState.Deleted;
}

public sealed class CarRepository(DmsDbContext db) : Repository<Car>(db), ICarRepository
{
    public IQueryable<Car> Catalog => All.Include(c => c.Trim).ThenInclude(t => t.Model).ThenInclude(m => m.Brand);

    public bool TryMarkSold(int carId) =>
        All.Where(c => c.CarId == carId && !c.IsSold)
           .ExecuteUpdate(changes => changes.SetProperty(c => c.IsSold, true)) == 1;
}

public sealed class OrderRepository(DmsDbContext db) : Repository<Order>(db), IOrderRepository
{
    public IQueryable<Order> History => All.Include(x => x.TradeIn).Include(x => x.Credit).Include(x => x.Services);
}
