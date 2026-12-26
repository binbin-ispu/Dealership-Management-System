using System.Data;
using Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public sealed class UnitOfWork(DmsDbContext db) : IUnitOfWork
{
    public void Migrate() => db.Database.Migrate();

    public void Save()
    {
        try { db.SaveChanges(); }
        catch (DbUpdateConcurrencyException e)
        {
            throw new InvalidOperationException("Запись уже изменена. Обновите список.", e);
        }
        catch (DbUpdateException e)
        {
            throw new InvalidOperationException("Невозможно сохранить запись. Проверьте уникальность полей и связи с другими записями.", e);
        }
        finally { db.ChangeTracker.Clear(); }
    }

    public void ExecuteTransaction(Action operation)
    {
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            operation();
            Save();
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
        finally { db.ChangeTracker.Clear(); }
    }
}
