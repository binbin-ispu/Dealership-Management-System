namespace Interfaces.DTO;

public sealed record Settings(string ConnectionString, bool DemoData, string Dealer, string Details);
public enum Access { Client, Manager, Admin }
public record Account(int Id, string Name, Access Role, int? EmployeeId);
public record Option(int Id, string Title)
{
    public override string ToString() => Title;
}
public record CarCard(int Id, string Brand, string Model, string Trim, string Body,
    string Specs, string Vin, string Color, int Year, int Mileage, decimal Price, string? Photo)
{
    public string Title => $"{Brand} {Model}";
    public string Info => $"{Year}   ·   {Color}   ·   {Mileage:N0} км   ·   {Body}";
    public string Description => $"{Trim}   ·   {Specs}";
    public string Caption => $"{Title} / {Trim} / {Vin} / {Price:N0} ₽";
}
public record Extra(int Id, string Name, decimal Price);
public record Exchange(string Car, int Year, int Mileage, decimal Value);
public record Financing(decimal DownPayment, int Months);
public record Loan(decimal DownPayment, int Months, decimal Principal, decimal Rate, decimal Monthly);
public record Payment(int Number, decimal Principal, decimal Interest, decimal Amount, decimal Balance);
public record SaleInput(int ClientId, int CarId, int? PromotionId, int[] Services,
    Exchange? TradeIn, Financing? Financing);
public record Quote(decimal Price, decimal Extras, decimal Percent, decimal Discount,
    decimal TradeIn, decimal Forfeited, decimal Total, Loan? Loan);
public record Receipt(string Dealer, string Details, string Client, string Passport, string Phone,
    string Manager, CarCard Car, string? Promotion, Extra[] Services, Exchange? Exchange, Quote Quote);
public record Sale(int Id, DateTime Date, int ManagerId, Receipt Receipt);
public record OrderOptions(Option[] Clients, CarCard[] Cars, Option[] Promotions, Extra[] Services);

public enum Section { Brands, Models, Trims, Cars, Clients, Employees, Promotions, Services, Users }
public record Row(int Id, string Title, string Detail, string[] Values);
public record DirectoryData(Row[] Rows, Dictionary<int, Option[]> Choices);

public enum ReportType { Sales, Services, Stock }
public record ReportQuery(ReportType Type, DateTime From, DateTime To, int ManagerId,
    string? Brand, string? Model);
public record Report(string[] Headers, List<string[]> Rows, string Summary);
public record Filters(Option[] Managers, string[] Brands, string[] Models);
