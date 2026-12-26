using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Interfaces.DTO;
using Interfaces.Services;

namespace DMS.ViewModels;

public sealed partial class ReportViewModel(IReportService service, Notice notice) : ObservableObject
{
    public string[] Types { get; } = ["Продажи за период", "Дополнительные услуги", "Складские остатки"];
    [ObservableProperty] public partial int Type { get; set; }
    [ObservableProperty] public partial bool Sales { get; set; } = true;
    [ObservableProperty] public partial bool Period { get; set; } = true;
    [ObservableProperty] public partial DateTime? From { get; set; } = DateTime.Today.AddMonths(-1);
    [ObservableProperty] public partial DateTime? To { get; set; } = DateTime.Today;
    [ObservableProperty] public partial Option[] Managers { get; set; } = [];
    [ObservableProperty] public partial string[] Brands { get; set; } = [];
    [ObservableProperty] public partial string[] Models { get; set; } = [];
    [ObservableProperty] public partial Option? Manager { get; set; }
    [ObservableProperty] public partial string? Brand { get; set; }
    [ObservableProperty] public partial string? Model { get; set; }
    [ObservableProperty] public partial Report? Result { get; set; }

    public void Clear()
    {
        Result = null;
        Managers = [];
        Brands = Models = [];
    }

    public void Load()
    {
        var f = service.Filters();
        Managers = [new(0, "Все менеджеры"), .. f.Managers];
        Brands = ["Все марки", .. f.Brands];
        Models = ["Все модели", .. f.Models];
        Reset();
    }

    [RelayCommand]
    private void Reset()
    {
        Manager = Managers[0];
        Brand = Brands[0];
        Model = Models[0];
        From = DateTime.Today.AddMonths(-1);
        To = DateTime.Today;
        Build();
    }

    partial void OnTypeChanged(int value)
    {
        Sales = value == 0;
        Period = value != 2;
        Result = null;
        if (value >= 0 && Managers.Length != 0) Build();
    }

    [RelayCommand]
    private void Build() => notice.Run(() =>
    {
        Result = null;
        Result = service.Build(new((ReportType)Type, From ?? DateTime.Today, To ?? DateTime.Today,
            Manager?.Id ?? 0, Brand == Brands[0] ? null : Brand, Model == Models[0] ? null : Model));
    });
}

