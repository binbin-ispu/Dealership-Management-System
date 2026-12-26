using DomainModel.Entities;
using Interfaces.DTO;
using Interfaces.Repository;
using Interfaces.Services;

namespace BLL.Services;

public sealed class CatalogService(ICarRepository cars, IAuthService auth) : ICatalogService
{
    internal static CarCard Describe(Car c)
    {
        var t = c.Trim;
        return new(c.CarId, t.Model.Brand.Name, t.Model.ModelName, t.TrimName, t.Model.BodyType,
            $"{t.EngineVolume:F1} л · {t.Horsepower} л.с. · {t.Transmission} · {t.FuelType}",
            c.Vin, c.Color, c.ProdYear, c.Mileage, c.Price, c.PhotoUrl);
    }

    public CarCard[] Available()
    {
        auth.Require(Access.Client, Access.Manager, Access.Admin);
        return cars.Catalog.Where(c => !c.IsSold).OrderBy(c => c.Price).AsEnumerable().Select(Describe).ToArray();
    }
}
