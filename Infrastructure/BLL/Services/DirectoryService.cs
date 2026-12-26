using System.Text.RegularExpressions;
using DomainModel.Entities;
using Interfaces;
using Interfaces.DTO;
using Interfaces.Repository;
using Interfaces.Services;
using static BLL.Services.Validation;

namespace BLL.Services;

public sealed class DirectoryService(IAuthService auth, IUnitOfWork work,
    IRepository<Brand> brands, IRepository<Model> models, IRepository<Trim> trims, ICarRepository cars,
    IRepository<Client> clients, IRepository<Employee> employees, IRepository<User> users,
    IRepository<Promotion> promotions, IRepository<AdditionalService> services) : IDirectoryService
{
    private Account Authorize(Section section) => section is Section.Clients or Section.Cars
        ? auth.Require(Access.Manager, Access.Admin) : auth.Require(Access.Admin);

    private static readonly string[] Roles = ["Клиент", "Менеджер", "Администратор"];

    public DirectoryData Load(Section section)
    {
        Authorize(section);
        Dictionary<int, Option[]> choices = [];
        var rows = new List<Row>();
        void Add(int id, string title, string detail, params object[] values) =>
            rows.Add(new(id, title, detail, values.Select(v => v.ToString() ?? "").ToArray()));

        switch (section)
        {
            case Section.Brands:
                foreach (var b in brands.All) Add(b.BrandId, b.Name, b.Country, b.Name, b.Country);
                break;
            case Section.Models:
                choices[0] = brands.All.Select(b => new Option(b.BrandId, b.Name)).ToArray();
                foreach (var m in models.All.Select(m => new { Item = m, m.Brand.Name }))
                    Add(m.Item.ModelId, $"{m.Name} {m.Item.ModelName}", m.Item.BodyType,
                        m.Item.BrandId, m.Item.ModelName, m.Item.BodyType);
                break;
            case Section.Trims:
                choices[0] = models.All.Select(m => new Option(m.ModelId,
                    m.Brand.Name + " " + m.ModelName + " · " + m.BodyType)).ToArray();
                foreach (var t in trims.All)
                    Add(t.TrimId, $"{choices[0].First(x => x.Id == t.ModelId)} / {t.TrimName}",
                        $"{t.EngineVolume:F1} л · {t.Horsepower} л.с. · {t.Transmission} · {t.FuelType}",
                        t.ModelId, t.TrimName, t.EngineVolume, t.Horsepower, t.Transmission, t.FuelType);
                break;
            case Section.Cars:
                choices[0] = trims.All.Select(t => new Option(t.TrimId,
                    t.Model.Brand.Name + " " + t.Model.ModelName + " · " + t.Model.BodyType + " · " + t.TrimName)).ToArray();
                foreach (var car in cars.Catalog.Where(c => !c.IsSold))
                {
                    var c = CatalogService.Describe(car);
                    Add(c.Id, $"{c.Title} / {c.Trim} · {c.Price:N2} ₽", $"{c.Vin} · {c.Info}",
                        car.TrimId, c.Vin, c.Color, c.Year, c.Mileage, c.Price, c.Photo ?? "");
                }
                break;
            case Section.Clients:
                foreach (var c in clients.All)
                    Add(c.ClientId, c.FullName, c.Phone, c.FullName, c.Phone, c.Passport);
                break;
            case Section.Employees:
                foreach (var e in employees.All)
                    Add(e.EmployeeId, e.FullName, $"{e.Position} · {e.Phone}", e.FullName, e.Phone, e.Position);
                break;
            case Section.Promotions:
                foreach (var p in promotions.All)
                    Add(p.PromotionId, p.Title, $"{p.DiscountPercent:G29} % · {p.StartDate} — {p.EndDate}",
                        p.Title, p.DiscountPercent, p.StartDate, p.EndDate);
                break;
            case Section.Services:
                foreach (var s in services.All) Add(s.ServiceId, s.Name, $"{s.Price:N2} ₽", s.Name, s.Price);
                break;
            case Section.Users:
                choices[1] = Roles.Select((role, i) => new Option(i, role)).ToArray();
                // В едином списке знак отличает клиента от сотрудника с тем же ключом.
                choices[2] = employees.All.AsEnumerable().Select(e => new Option(e.EmployeeId, $"Сотрудник · {e.FullName} · {e.Phone}"))
                    .Concat(clients.All.AsEnumerable().Select(c => new Option(-c.ClientId, $"Клиент · {c.FullName} · {c.Phone}"))).ToArray();
                foreach (var u in users.All)
                {
                    int person = u.EmployeeId ?? -u.ClientId!.Value;
                    Add(u.UserId, $"{u.Login} · {Roles[(int)u.Role]}", choices[2].First(x => x.Id == person).Title,
                        u.Login, (int)u.Role, person, "");
                }
                break;
        }
        return new(rows.OrderBy(r => r.Title).ToArray(), choices);
    }

    public void Save(Section section, int id, string[] values)
    {
        var actor = Authorize(section);
        string V(int i) => Required(values[i]);
        int Key(int i) => Integer(V(i), 1, int.MaxValue);
        void Put<T>(IRepository<T> repo, T item) where T : class
        {
            if (id == 0) repo.Add(item);
            else repo.Update(item);
        }

        switch (section)
        {
            case Section.Brands:
                Put(brands, new Brand { BrandId = id, Name = V(0), Country = V(1) });
                break;
            case Section.Models:
                Put(models, new Model { ModelId = id, BrandId = Key(0), ModelName = V(1), BodyType = V(2) });
                break;
            case Section.Trims:
                decimal volume = Number(V(2), 0.1m, 100);
                Check(decimal.Round(volume, 1) == volume, "Объём двигателя задаётся с точностью до 0,1 л.");
                Put(trims, new Trim { TrimId = id, ModelId = Key(0), TrimName = V(1), EngineVolume = volume,
                    Horsepower = Key(3), Transmission = V(4), FuelType = V(5) });
                break;
            case Section.Cars:
                Check(id == 0 || !cars.Get(id).IsSold, "Автомобиль уже продан.");
                var vin = V(1).ToUpperInvariant();
                Check(Regex.IsMatch(vin, "^[A-HJ-NPR-Z0-9]{17}$"), "VIN должен содержать 17 знаков без I, O и Q.");
                var url = values[6].Trim();
                Check(url == "" || Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https",
                    "Укажите HTTPS-ссылку или оставьте поле пустым.");
                Put(cars, new Car { CarId = id, TrimId = Key(0), Vin = vin, Color = V(2),
                    ProdYear = Integer(V(3), 1886, DateTime.Today.Year + 1), Mileage = Integer(V(4), 0, int.MaxValue),
                    Price = Number(V(5), 0.01m), PhotoUrl = url == "" ? null : url });
                break;
            case Section.Clients:
                Put(clients, new Client { ClientId = id, FullName = V(0), Phone = Phone(V(1)), Passport = Passport(V(2)) });
                break;
            case Section.Employees:
                Put(employees, new Employee { EmployeeId = id, FullName = V(0), Phone = Phone(V(1)), Position = V(2) });
                break;
            case Section.Services:
                Put(services, new AdditionalService { ServiceId = id, Name = V(0), Price = Number(V(1)) });
                break;
            case Section.Promotions:
                Check(DateOnly.TryParse(V(2), out var start), "Проверьте дату начала акции.");
                Check(DateOnly.TryParse(V(3), out var end) && end >= start, "Проверьте дату окончания акции.");
                Put(promotions, new Promotion { PromotionId = id, Title = V(0), DiscountPercent = Number(V(1), 0.01m, 100),
                    StartDate = start, EndDate = end });
                break;
            case Section.Users:
                var user = id == 0 ? new User() : users.Get(id);
                var role = (UserRole)Integer(V(1), 0, 2);
                int person = Integer(V(2), -int.MaxValue, int.MaxValue);
                Check(role == UserRole.Client ? person < 0 : person > 0, "Выбранный человек не соответствует роли.");
                Check(actor.Id != id || (role == UserRole.Admin && actor.EmployeeId == person),
                    "Нельзя менять свою роль или привязку.");
                user.Login = V(0);
                user.Role = role;
                user.EmployeeId = person > 0 ? person : null;
                user.ClientId = person < 0 ? -person : null;
                if (id == 0 || values[3] != "") user.PasswordHash = Passwords.Hash(values[3]);
                Put(users, user);
                break;
        }
        work.Save();
    }

    public void Delete(Section section, int id)
    {
        var actor = Authorize(section);
        switch (section)
        {
            case Section.Brands: brands.Remove(brands.Get(id)); break;
            case Section.Models: models.Remove(models.Get(id)); break;
            case Section.Trims: trims.Remove(trims.Get(id)); break;
            case Section.Cars:
                var car = cars.Get(id);
                Check(!car.IsSold, "Автомобиль уже продан.");
                cars.Remove(car);
                break;
            case Section.Employees: employees.Remove(employees.Get(id)); break;
            case Section.Clients: clients.Remove(clients.Get(id)); break;
            case Section.Services: services.Remove(services.Get(id)); break;
            case Section.Promotions: promotions.Remove(promotions.Get(id)); break;
            case Section.Users:
                Check(actor.Id != id, "Нельзя удалить текущую учётную запись.");
                users.Remove(users.Get(id));
                break;
        }
        work.Save();
    }
}
