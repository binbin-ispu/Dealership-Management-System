using System.Globalization;
using System.Text.Json;
using BLL;
using Interfaces.DTO;

namespace DMS;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var culture = CultureInfo.GetCultureInfo("ru-RU");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.CurrentCulture = culture;
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        var config = JsonSerializer.Deserialize<Settings>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")))!;
        builder.Services.AddRepositories(config).AddServices();
        return builder.Build();
    }
}
