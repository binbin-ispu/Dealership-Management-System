using DomainModel.Entities;
using Interfaces;
using Interfaces.DTO;
using Interfaces.Repository;
using Interfaces.Services;

namespace BLL.Services;

public sealed class DatabaseService(IUnitOfWork work, Settings settings, IRepository<User> users,
    IRepository<Client> clients, IRepository<AdditionalService> services, IRepository<Promotion> promotions,
    ICarRepository cars, IOrderRepository orders, ICreditService credit) : IDatabaseService
{
    public void Initialize()
    {
        work.Migrate();
        if (users.All.Any()) return;
        work.ExecuteTransaction(() =>
        {
            if (users.All.Any()) return;
            var admin = Staff("admin", "Орлова Елена Андреевна", 1, UserRole.Admin);
            users.Add(admin);
            if (!settings.DemoData) return;
            var managers = new[] { Staff("manager", "Волков Илья Павлович", 2),
                Staff("manager2", "Климова Анна Игоревна", 3) };
            foreach (var manager in managers) users.Add(manager);
            string[] names = ["Поляков Иван Данилович", "Власова Мария Сергеевна", "Ильин Олег Петрович",
                "Сомова Дарья Игоревна", "Горин Денис Викторович", "Савина Любовь Олеговна"];
            var buyers = names.Select((name, i) => new Client
                { FullName = name, Passport = $"24416482{i:D2}", Phone = $"+791083564{i:D2}" }).ToArray();
            users.Add(new User { Login = "client", PasswordHash = Passwords.Hash("client"),
                Role = UserRole.Client, Client = buyers[0] });
            foreach (var buyer in buyers.Skip(1)) clients.Add(buyer);

            var today = DateOnly.FromDateTime(DateTime.Today);
            var promo = new Promotion { Title = "Сезонное предложение", DiscountPercent = 7.5m,
                StartDate = today.AddMonths(-2), EndDate = today.AddMonths(3) };
            promotions.Add(promo);
            promotions.Add(new Promotion { Title = "Выгодный старт", DiscountPercent = 5m,
                StartDate = today.AddMonths(-1), EndDate = today.AddYears(1) });
            var extras = new AdditionalService[]
            {
                new() { Name = "Защита картера", Price = 18900 },
                new() { Name = "Зимние шины", Price = 64000 },
                new() { Name = "Сигнализация", Price = 32500 },
                new() { Name = "Комплект ковриков", Price = 5900 }
            };
            foreach (var extra in extras) services.Add(extra);
            var inventory = SeedCars();
            work.Save();
            for (int i = 0; i < buyers.Length; i++)
            {
                var car = inventory[i * 7];
                var employee = managers[i % 2].Employee!;
                var buyer = buyers[i];
                var service = extras[i % extras.Length];
                Extra[] selected = [new(service.ServiceId, service.Name, service.Price)];
                var promotion = i % 2 == 0 ? promo : null;
                var input = new SaleInput(buyer.ClientId, car.CarId, promotion?.PromotionId, [service.ServiceId],
                    i == 0 ? new Exchange("Ford Focus", 2015, 135000, 520000) : null,
                    i % 3 == 0 ? new Financing(350000, 36) : null);
                var quote = OrderService.Price(car.Price, selected, promotion?.DiscountPercent ?? 0, input, credit);
                Receipt receipt = new(settings.Dealer, settings.Details, buyer.FullName, buyer.Passport,
                    buyer.Phone, employee.FullName, CatalogService.Describe(car), promotion?.Title, selected, input.TradeIn, quote);
                Validation.Check(cars.TryMarkSold(car.CarId), "Не удалось загрузить примеры продаж.");
                orders.Add(OrderService.ToOrder(input, receipt, employee.EmployeeId, DateTime.Now.AddDays(-i * 3)));
            }
        });
    }

    private static User Staff(string login, string name, int index, UserRole role = UserRole.Manager) => new()
    {
        Login = login, Role = role, PasswordHash = Passwords.Hash(role == UserRole.Admin ? "admin" : "manager"),
        Employee = new Employee { FullName = name, Phone = $"+79205487310{index}",
            Position = role == UserRole.Admin ? "Администратор" : "Менеджер по продажам" }
    };

    private List<Car> SeedCars()
    {
        var catalog = new (string Brand, string Country, string Model, string Body, decimal Volume, int Hp, int Price)[]
        {
            ("Toyota","Япония","Camry","Седан",2.5m,200,3590000),
            ("Toyota","Япония","RAV4","Кроссовер",2.0m,149,3980000),
            ("Kia","Республика Корея","K5","Седан",2.0m,150,2790000),
            ("Kia","Республика Корея","Sportage","Кроссовер",2.0m,150,3140000),
            ("Hyundai","Республика Корея","Tucson","Кроссовер",2.0m,150,3170000),
            ("Hyundai","Республика Корея","Sonata","Седан",2.5m,180,3150000),
            ("Mazda","Япония","CX-5","Кроссовер",2.0m,150,3350000),
            ("Mazda","Япония","Mazda3","Хетчбэк",2.0m,150,2490000),
            ("Volkswagen","Германия","Tiguan","Кроссовер",2.0m,180,4100000),
            ("Volkswagen","Германия","Polo","Лифтбэк",1.6m,110,1790000)
        };
        var list = new List<Car>();
        string[] colors = ["Графитовый", "Белый", "Серебристый", "Синий", "Чёрный"];
        foreach (var group in catalog.GroupBy(c => c.Brand))
        {
            var brand = new Brand { Name = group.Key, Country = group.First().Country };
            foreach (var row in group)
            {
                var model = new Model { Brand = brand, ModelName = row.Model, BodyType = row.Body };
                var trims = new[] { "Comfort", "Premium" }.Select((name, i) => new Trim { Model = model,
                    TrimName = name, EngineVolume = row.Volume, Horsepower = row.Hp, Transmission = i == 0 ? "АТ 6" : "АТ 8",
                    FuelType = "Бензин" }).ToArray();
                for (int i = 0; i < 5; i++)
                {
                    var car = new Car { Trim = trims[i % 2], Color = colors[i], Vin = $"DMS{list.Count + 1:D14}",
                        Price = row.Price + i % 2 * 230000 - i * 108000, ProdYear = DateTime.Today.Year - i,
                        Mileage = i < 2 ? 0 : 12500 * i };
                    cars.Add(car);
                    list.Add(car);
                }
            }
        }
        return list;
    }
}
