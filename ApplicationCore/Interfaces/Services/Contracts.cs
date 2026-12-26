using Interfaces.DTO;

namespace Interfaces.Services;

public interface IDatabaseService { void Initialize(); }
public interface IAuthService
{
    Account? Current { get; }
    Account SignIn(string login, string password);
    void Register(string name, string phone, string passport, string login, string password);
    void SignOut();
    Account Require(params Access[] roles);
}
public interface ICatalogService { CarCard[] Available(); }
public interface IDirectoryService
{
    DirectoryData Load(Section section);
    void Save(Section section, int id, string[] values);
    void Delete(Section section, int id);
}
public interface ICreditService
{
    Loan Calculate(decimal total, Financing terms);
    IReadOnlyList<Payment> Schedule(Loan loan);
}
public interface IOrderService
{
    OrderOptions Options();
    Receipt Preview(SaleInput input);
    Sale Commit(SaleInput input, Receipt confirmed);
    Sale[] History();
}
public interface IReportService
{
    Filters Filters();
    Report Build(ReportQuery query);
}
