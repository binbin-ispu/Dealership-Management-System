using DomainModel.Entities;
using Interfaces.DTO;
using Interfaces.Repository;
using Interfaces.Services;
using static BLL.Services.Validation;

namespace BLL.Services;

public sealed class ReportService(IAuthService auth, IOrderRepository orders, ICatalogService catalog,
    IRepository<User> users, IRepository<Brand> brands, IRepository<Model> models) : IReportService
{
    public Filters Filters()
    {
        auth.Require(Access.Admin);
        var sales = orders.All.OrderByDescending(x => x.OrderDate).AsEnumerable().Select(OrderService.Read).ToArray();
        var managers = users.All.Where(u => u.Role == UserRole.Manager)
            .Select(u => new Option(u.EmployeeId!.Value, u.Employee!.FullName)).ToList();
        return new(managers.Concat(sales.Select(s => new Option(s.ManagerId, s.Receipt.Manager)))
                .DistinctBy(m => m.Id).OrderBy(m => m.Title).ToArray(),
            brands.All.Select(b => b.Name).AsEnumerable().Union(sales.Select(s => s.Receipt.Car.Brand)).Order().ToArray(),
            models.All.Select(m => m.ModelName).AsEnumerable().Union(sales.Select(s => s.Receipt.Car.Model)).Order().ToArray());
    }
    public Report Build(ReportQuery query)
    {
        auth.Require(Access.Admin);
        if (query.Type == ReportType.Stock)
        {
            var cars = catalog.Available();
            return new(["Автомобиль", "Комплектация", "Кол-во", "Стоимость, ₽"],
                cars.GroupBy(c => new { c.Title, c.Trim }).OrderBy(g => g.Key.Title)
                    .Select(g => new[] { g.Key.Title, g.Key.Trim, $"{g.Count()}", $"{g.Sum(x => x.Price):N2}" }).ToList(),
                $"На складе {cars.Length} авто   ·   {cars.Sum(x => x.Price):N2} ₽");
        }
        Check(query.From.Date <= query.To.Date, "Дата начала позже даты окончания.");
        var start = query.From.Date;
        var end = query.To.Date.AddDays(1);
        var sales = orders.All.Where(o => o.OrderDate >= start && o.OrderDate < end)
            .OrderByDescending(x => x.OrderDate).AsEnumerable().Select(OrderService.Read).ToArray();

        if (query.Type == ReportType.Services)
        {
            var rows = sales.SelectMany(s => s.Receipt.Services).ToArray();
            return new(["Услуга", "Кол-во", "Сумма до скидки, ₽"],
                rows.GroupBy(x => new { x.Id, x.Name }).OrderByDescending(g => g.Count())
                    .Select(g => new[] { g.Key.Name, $"{g.Count()}", $"{g.Sum(x => x.Price):N2}" }).ToList(),
                $"Оказано услуг {rows.Length}   ·   {rows.Sum(x => x.Price):N2} ₽ до скидок");
        }

        var result = sales.Where(s => (query.ManagerId == 0 || s.ManagerId == query.ManagerId)
            && (query.Brand == null || s.Receipt.Car.Brand == query.Brand)
            && (query.Model == null || s.Receipt.Car.Model == query.Model)).ToArray();
        decimal sum = result.Sum(s => s.Receipt.Quote.Total);
        return new(["Сделка", "Дата", "Менеджер", "Автомобиль", "Итого, ₽"],
            result.Select(s => new[] { $"№ {s.Id}", $"{s.Date:dd.MM.yyyy}", s.Receipt.Manager,
                s.Receipt.Car.Title, $"{s.Receipt.Quote.Total:N2}" }).ToList(),
            $"Сделок {result.Length}   ·   Сумма {sum:N2} ₽   ·   Средний чек {sum / Math.Max(1, result.Length):N2} ₽");
    }
}

