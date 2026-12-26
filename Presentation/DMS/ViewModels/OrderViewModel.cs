using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Interfaces.DTO;
using Interfaces.Services;

namespace DMS.ViewModels;

public partial class ExtraChoice(Extra item) : ObservableObject
{
    public int Id => item.Id;
    public string Label => $"{item.Name}   ·   {item.Price:N2} ₽";
    [ObservableProperty] public partial bool Chosen { get; set; }
}

public sealed partial class OrderViewModel(IOrderService service, PdfDocuments pdf, Notice notice) : ObservableObject
{
    [ObservableProperty] public partial CarCard[] Cars { get; set; } = [];
    [ObservableProperty] public partial Option[] Clients { get; set; } = [];
    [ObservableProperty] public partial Option[] Promotions { get; set; } = [];
    [ObservableProperty] public partial ExtraChoice[] Services { get; set; } = [];
    [ObservableProperty] public partial CarCard? Car { get; set; }
    [ObservableProperty] public partial Option? Client { get; set; }
    [ObservableProperty] public partial Option? Promo { get; set; }
    [ObservableProperty] public partial bool Trade { get; set; }
    [ObservableProperty] public partial bool Finance { get; set; }
    [ObservableProperty] public partial string TradeCar { get; set; } = "";
    [ObservableProperty] public partial string Year { get; set; } = "";
    [ObservableProperty] public partial string Mileage { get; set; } = "";
    [ObservableProperty] public partial string Value { get; set; } = "";
    [ObservableProperty] public partial string Down { get; set; } = "0";
    [ObservableProperty] public partial string Months { get; set; } = "36";
    [ObservableProperty] public partial string Summary { get; set; } = "";
    [ObservableProperty] public partial bool Ready { get; set; }
    [ObservableProperty] public partial Sale[] History { get; set; } = [];
    [ObservableProperty] public partial Sale? Selected { get; set; }
    [ObservableProperty] public partial string Details { get; set; } = "";
    [ObservableProperty] public partial bool HasSale { get; set; }
    [ObservableProperty] public partial bool Busy { get; set; }
    [ObservableProperty] public partial bool Editable { get; set; } = true;
    private Receipt? preview;



    public void Clear()
    {
        Editable = true;
        Cars = [];
        Clients = Promotions = [];
        Services = [];
        Car = null;
        Client = Promo = null;
        Selected = null;
        History = [];
        Trade = Finance = Ready = false;
        TradeCar = Year = Mileage = Value = Summary = Details = "";
        Down = "0";
        Months = "36";
        preview = null;
    }

    public void Load()
    {
        var opts = service.Options();
        Clear();
        Cars = opts.Cars;
        Clients = opts.Clients;
        Promotions = [new Option(0, "Без акции"), .. opts.Promotions];
        Promo = Promotions[0];
        Services = opts.Services.Select(e => new ExtraChoice(e)).ToArray();
        foreach (var item in Services) item.PropertyChanged += (_, _) => Invalidate();
    }

    public void LoadHistory()
    {
        Clear();
        History = service.History();
        Selected = History.FirstOrDefault();
    }

    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(Car) or nameof(Client) or nameof(Promo) or nameof(Trade)
            or nameof(Finance) or nameof(TradeCar) or nameof(Year) or nameof(Mileage)
            or nameof(Value) or nameof(Down) or nameof(Months)) Invalidate();
    }

    private void Invalidate()
    {
        Ready = false;
        preview = null;
        Summary = "";
    }

    private static decimal Money(string text)
    {
        if (!decimal.TryParse(text.Replace('.', ','), out var amount) || amount < 0 || decimal.Round(amount, 2) != amount)
            throw new InvalidOperationException("Проверьте денежные значения.");
        return amount;
    }

    private SaleInput Input()
    {
        if (Client == null || Car == null) throw new InvalidOperationException("Выберите клиента и автомобиль.");
        return new(Client.Id, Car.Id, Promo?.Id > 0 ? Promo.Id : null,
            Services.Where(e => e.Chosen).Select(e => e.Id).ToArray(),
            Trade ? new(TradeCar.Trim(), int.Parse(Year), int.Parse(Mileage), Money(Value)) : null,
            Finance ? new(Money(Down), int.Parse(Months)) : null);
    }

    [RelayCommand]
    private void Calculate() => notice.Run(() =>
    {
        Invalidate();
        preview = service.Preview(Input());
        Summary = Describe(preview);
        Ready = true;
    });

    [RelayCommand]
    private async Task Commit()
    {
        if (!Ready || preview == null || Busy || !Editable) return;
        Ready = false;
        Sale? saved = null;
        notice.Run(() =>
        {
            saved = service.Commit(Input(), preview);
            Editable = false;
            Selected = saved;
            Summary = $"Сделка № {saved.Id} проведена.\n\n" + Describe(saved.Receipt);
            preview = null;
        });
        if (saved != null) await Print();
    }

    partial void OnSelectedChanged(Sale? value)
    {
        HasSale = value != null;
        Details = value == null ? "" : $"Заказ № {value.Id}   ·   {value.Date:dd.MM.yyyy HH:mm}\n\n" + Describe(value.Receipt);
    }

    [RelayCommand]
    private async Task Print()
    {
        if (Selected is not { } sale || Busy) return;
        Busy = true;
        notice.Message = $"Сделка № {sale.Id} сохранена. Формирование PDF…";
        try
        {
            var folder = await pdf.Export(sale);
            if (Selected == sale) notice.Message = $"Документы сохранены в {folder}";
        }
        catch (Exception e)
        {
            if (Selected == sale) notice.Message = $"Сделка № {sale.Id} сохранена. Повторите печать из истории. {e.Message}";
        }
        finally { Busy = false; }
    }

    private static string Describe(Receipt r)
    {
        var q = r.Quote;
        var lines = new List<string>
        {
            r.Client, $"Менеджер · {r.Manager}", "", r.Car.Title + " · " + r.Car.Trim, r.Car.Vin,
            $"Автомобиль     {q.Price:N2} ₽"
        };
        lines.AddRange(r.Services.Select(s => $"{s.Name}     {s.Price:N2} ₽"));
        if (r.Promotion != null) lines.Add($"{r.Promotion} ({q.Percent:G29} %)     −{q.Discount:N2} ₽");
        if (r.Exchange is { } t) lines.Add($"Трейд-ин · {t.Car}, {t.Year}, {t.Mileage:N0} км     −{t.Value:N2} ₽");
        if (q.Forfeited > 0) lines.Add($"Разница сгорает · {q.Forfeited:N2} ₽");
        lines.Add($"\nИТОГО     {q.Total:N2} ₽");
        if (q.Loan is { } l)
            lines.Add($"\nКредит · {l.Rate:G29} % · {l.Months} мес.\nВзнос {l.DownPayment:N2} ₽\nСумма кредита {l.Principal:N2} ₽\nПлатёж {l.Monthly:N2} ₽/мес.");
        return string.Join("\n", lines);
    }
}


