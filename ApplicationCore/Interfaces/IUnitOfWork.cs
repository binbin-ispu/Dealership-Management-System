namespace Interfaces;

public interface IUnitOfWork
{
    void Migrate();
    void Save();
    void ExecuteTransaction(Action operation);
}
