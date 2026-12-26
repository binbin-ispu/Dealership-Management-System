using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Interfaces.DTO;
using Interfaces.Services;

namespace DMS.ViewModels;

public sealed partial class CatalogViewModel(ICatalogService service, Notice notice) : ObservableObject
{
    private CarCard[] source = [];
    private static readonly HttpClient Web = new() { Timeout = TimeSpan.FromSeconds(7) };
    private readonly Dictionary<string, (string Photo, string Source)> cache = [];

    [ObservableProperty] public partial CarCard[] Items { get; set; } = [];
    [ObservableProperty] public partial CarCard? Selected { get; set; }
    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty] public partial string From { get; set; } = "";
    [ObservableProperty] public partial string To { get; set; } = "";
    [ObservableProperty] public partial string Count { get; set; } = "";
    [ObservableProperty] public partial ImageSource? Photo { get; set; }
    [ObservableProperty] public partial string PhotoNote { get; set; } = "";
    private string? attribution;

    [RelayCommand]
    public void Load() => notice.Run(() =>
    {
        source = service.Available();
        Search = From = To = "";
        Apply();
    });

    [RelayCommand]
    private void Apply() => notice.Run(() =>
    {
        decimal min = string.IsNullOrWhiteSpace(From) ? 0 : decimal.Parse(From);
        decimal max = string.IsNullOrWhiteSpace(To) ? decimal.MaxValue : decimal.Parse(To);
        if (min < 0 || min > max) throw new InvalidOperationException("Проверьте диапазон цен.");
        var terms = Search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Items = source.Where(c => c.Price >= min && c.Price <= max && terms.All(t =>
            $"{c.Caption} {c.Info} {c.Description}".Contains(t, StringComparison.OrdinalIgnoreCase))).ToArray();
        Selected = Items.FirstOrDefault();
        Count = $"В наличии   /   {Items.Length}";
    });

    partial void OnSelectedChanged(CarCard? value)
    {
        Photo = null;
        attribution = null;
        PhotoNote = "";

        if (value != null) _ = LoadPhoto(value);
    }

    private async Task LoadPhoto(CarCard car)
    {
        try
        {
            PhotoNote = "Загрузка изображения…";

            string imageUrl;
            string sourceUrl;

            // Если ссылка указана вручную
            if (!string.IsNullOrWhiteSpace(car.Photo))
            {
                imageUrl = car.Photo;
                sourceUrl = car.Photo;
            }
            else
            {
                // Автоматический поиск фотографии
                if (!cache.TryGetValue(car.Title, out var result))
                {
                    string title = car.Model.StartsWith(car.Brand)
                        ? car.Model
                        : car.Title;

                    string url =
                        "https://en.wikipedia.org/w/api.php" +
                        "?action=query&prop=pageimages&format=json" +
                        "&formatversion=2&piprop=thumbnail%7Cname" +
                        "&pilicense=free&pithumbsize=1280&redirects=1" +
                        "&titles=" + Uri.EscapeDataString(title);

                    using var request =
                        new HttpRequestMessage(HttpMethod.Get, url);

                    request.Headers.UserAgent.ParseAdd(
                        "DMS-Coursework/1.0 (Windows; MAUI)");

                    using var response = await Web.SendAsync(request);
                    response.EnsureSuccessStatusCode();

                    using var doc = JsonDocument.Parse(
                        await response.Content.ReadAsStringAsync());

                    var page = doc.RootElement
                        .GetProperty("query")
                        .GetProperty("pages")[0];

                    result = (
                        page.GetProperty("thumbnail")
                            .GetProperty("source").GetString()!,

                        "https://commons.wikimedia.org/wiki/File:" +
                        Uri.EscapeDataString(
                            page.GetProperty("pageimage").GetString()!)
                    );

                    cache[car.Title] = result;
                }

                imageUrl = result.Photo;
                sourceUrl = result.Source;
            }

            // Самостоятельно скачиваем фотографию
            using var imageRequest =
                new HttpRequestMessage(HttpMethod.Get, imageUrl);

            imageRequest.Headers.UserAgent.ParseAdd(
                "DMS-Coursework/1.0 (Windows; MAUI)");

            using var imageResponse = await Web.SendAsync(imageRequest);

            imageResponse.EnsureSuccessStatusCode();

            byte[] imageBytes =
                await imageResponse.Content.ReadAsByteArrayAsync();

            if (Selected != car)
                return;

            // Передаём MAUI уже загруженное изображение
            Photo = ImageSource.FromStream(
                () => new MemoryStream(imageBytes));

            attribution = sourceUrl;

            PhotoNote = string.IsNullOrWhiteSpace(car.Photo)
                ? "Пример модели · Wikimedia · автор и лицензия ↗"
                : "Открыть источник фотографии ↗";
        }
        catch (Exception ex)
        {
            if (Selected == car)
            {
                Photo = null;
                PhotoNote = $"Ошибка загрузки: {ex.Message}";
            }
        }
    }

    [RelayCommand]
    private async Task Source()
    {
        if (attribution != null) await Launcher.Default.TryOpenAsync(new Uri(attribution));
    }
}


