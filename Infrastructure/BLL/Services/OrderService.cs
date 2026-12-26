using System.Text.Json;
using OrderServiceEntity = DomainModel.Entities.OrderService;
using DomainModel.Entities;
using Interfaces;
using Interfaces.DTO;
using Interfaces.Repository;
using Interfaces.Services;
using static BLL.Services.Validation;
using static BLL.Services.CreditService;

namespace BLL.Services;

public sealed class OrderService(IAuthService auth, ICatalogService catalog, ICreditService credit,
    ICarRepository cars, IOrderRepository orders, IRepository<Client> clients, IRepository<Employee> employees,
    IRepository<AdditionalService> services, IRepository<Promotion> promotions, IUnitOfWork work,
    Settings settings) : IOrderService
{
    private const string Sold = "Автомобиль уже продан другим менеджером. Сделка отменена.";

    private IQueryable<Promotion> Active()
    {
        var date = DateOnly.FromDateTime(DateTime.Today);
        return promotions.All.Where(p => p.StartDate <= date && date <= p.EndDate);
    }

    public OrderOptions Options()
    {
        auth.Require(Access.Manager);
        return new(clients.All.OrderBy(c => c.FullName).AsEnumerable()
                .Select(c => new Option(c.ClientId, $"{c.FullName} · {c.Phone}")).ToArray(),
            catalog.Available(), Active().AsEnumerable()
                .Select(p => new Option(p.PromotionId, $"{p.Title} (−{p.DiscountPercent:G29} %)")).ToArray(),
            services.All.Select(s => new Extra(s.ServiceId, s.Name, s.Price)).ToArray());
    }

    public Receipt Preview(SaleInput input)
    {
        int employee = auth.Require(Access.Manager).EmployeeId!.Value;
        return Calculate(input, employee, false);
    }

    private Receipt Calculate(SaleInput input, int employee, bool reserved)
    {
        var car = cars.Catalog.SingleOrDefault(c => c.CarId == input.CarId)
            ?? throw new InvalidOperationException("Выберите автомобиль.");
        Check(reserved || !car.IsSold, Sold);
        var client = clients.Get(input.ClientId);
        var manager = employees.Get(employee);
        var promotion = input.PromotionId is int id
            ? Active().SingleOrDefault(p => p.PromotionId == id)
              ?? throw new InvalidOperationException("Акция больше не действует.") : null;
        var ids = input.Services;
        var extras = services.All.Where(s => ids.Contains(s.ServiceId)).OrderBy(s => s.ServiceId)
            .Select(s => new Extra(s.ServiceId, s.Name, s.Price)).ToArray();
        Check(extras.Length == ids.Length, "Проверьте выбранные услуги.");
        if (input.TradeIn is { } trade)
        {
            Required(trade.Car);
            Check(trade.Year >= 1886 && trade.Year <= DateTime.Today.Year + 1 && trade.Mileage >= 0 &&
                trade.Value > 0 && Money(trade.Value) == trade.Value, "Проверьте данные трейд-ин.");
        }
        var quote = Price(car.Price, extras, promotion?.DiscountPercent ?? 0, input, credit);
        return new(settings.Dealer, settings.Details, client.FullName, client.Passport, client.Phone,
            manager.FullName, CatalogService.Describe(car), promotion?.Title, extras, input.TradeIn, quote);
    }

    internal static Quote Price(decimal carPrice, Extra[] extras, decimal percent, SaleInput input, ICreditService credit)
    {
        decimal amount = extras.Sum(x => x.Price);
        decimal beforeTrade = Money((carPrice + amount) * (1 - percent / 100));
        decimal exchange = input.TradeIn?.Value ?? 0;
        decimal total = Math.Max(0, beforeTrade - exchange);
        var loan = input.Financing == null ? null : credit.Calculate(total, input.Financing);
        return new Quote(carPrice, amount, percent, carPrice + amount - beforeTrade,
            exchange, Math.Max(0, exchange - beforeTrade), total, loan);
    }
    public Sale Commit(SaleInput input, Receipt confirmed)
    {
        int employee = auth.Require(Access.Manager).EmployeeId!.Value;
        Order order = null!;
        work.ExecuteTransaction(() =>
        {
            // UPDATE получает блокировку до повторного чтения цен и проверки условий.
            Check(cars.TryMarkSold(input.CarId), Sold);
            var receipt = Calculate(input, employee, true);
            Check(JsonSerializer.Serialize(receipt) == JsonSerializer.Serialize(confirmed),
                "Условия сделки изменились. Повторите расчёт.");
            order = ToOrder(input, receipt, employee, DateTime.Now);
            orders.Add(order);
        });
        return Read(order);
    }

    internal static Order ToOrder(SaleInput input, Receipt receipt, int employee, DateTime date)
    {
        var q = receipt.Quote;
        return new Order
        {
            ClientId = input.ClientId, CarId = input.CarId, EmployeeId = employee, OrderDate = date,
            CarPriceAtMoment = q.Price, DiscountPercentAtMoment = q.Percent,
            PromotionId = input.PromotionId, TotalPrice = q.Total, DocumentJson = JsonSerializer.Serialize(receipt),
            Services = receipt.Services.Select(s => new OrderServiceEntity
                { ServiceId = s.Id, PriceAtMoment = s.Price }).ToList(),
            TradeIn = receipt.Exchange is { } t ? new TradeIn
            {
                ClientId = input.ClientId, BrandModel = t.Car, Mileage = t.Mileage,
                ProdYear = t.Year, EstimatedValue = t.Value
            } : null,
            Credit = q.Loan is { } l ? new Credit
            {
                DownPayment = l.DownPayment, AnnualRate = l.Rate, Months = l.Months,
                Amount = l.Principal, MonthlyPayment = l.Monthly
            } : null
        };
    }

    internal static Sale Read(Order o) =>
        new(o.OrderId, o.OrderDate, o.EmployeeId, JsonSerializer.Deserialize<Receipt>(o.DocumentJson)!);

    public Sale[] History()
    {
        auth.Require(Access.Manager);
        return orders.History.OrderByDescending(x => x.OrderDate).AsEnumerable().Select(Read).ToArray();
    }
}

