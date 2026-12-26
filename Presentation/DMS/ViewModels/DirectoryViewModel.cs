using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Interfaces.DTO;
using Interfaces.Services;

namespace DMS.ViewModels;

public partial class Field : ObservableObject
{
    public required string Label { get; init; }
    public bool Secret { get; init; }
    public Option[]? Choices { get; init; }
    public bool HasList => Choices != null;
    public bool HasEntry => !HasList;

    [ObservableProperty] public partial Option? Selected { get; set; }
    [ObservableProperty] public partial string Value { get; set; } = "";
    public string Read() => HasList ? Selected?.Id.ToString() ?? "" : Value;
}

public sealed partial class DirectoryViewModel(IDirectoryService service, Notice notice) : ObservableObject
{
    private Section section;
    private DirectoryData data = new([], []);
    [ObservableProperty] public partial Row[] Rows { get; set; } = [];
    [ObservableProperty] public partial Row? Selected { get; set; }
    [ObservableProperty] public partial Field[] Fields { get; set; } = [];
    [ObservableProperty] public partial string Mode { get; set; } = "";
    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty] public partial bool Editing { get; set; }
    [ObservableProperty] public partial bool Deleting { get; set; }

    public void Clear()
    {
        data = new([], []);
        Rows = [];
        Selected = null;
        Fields = [];
        Search = "";
    }

    public void Load(Section target)
    {
        var loaded = service.Load(target);
        section = target;
        data = loaded;
        Search = "";
        Rows = data.Rows;
        New();
    }

    partial void OnSearchChanged(string value) => Rows = data.Rows.Where(r =>
        $"{r.Title} {r.Detail}".Contains(value, StringComparison.OrdinalIgnoreCase)).ToArray();

    partial void OnSelectedChanged(Row? value) => Edit(value);

    [RelayCommand]
    private void New()
    {
        Selected = null;
        Edit(null);
    }

    private void Edit(Row? row)
    {
        Editing = row != null;
        Deleting = false;
        Mode = row == null ? "Новая запись" : $"Изменение записи № {row.Id}";
        string[] names = section switch
        {
            Section.Brands => ["Название", "Страна"],
            Section.Models => ["Марка", "Название модели", "Тип кузова"],
            Section.Trims => ["Модель", "Название комплектации", "Объём двигателя, л", "Мощность, л.с.", "Коробка передач", "Топливо"],
            Section.Cars => ["Комплектация", "VIN", "Цвет", "Год выпуска", "Пробег, км", "Цена, ₽", "Фото · HTTPS, пусто для автопоиска"],
            Section.Clients => ["ФИО", "Телефон", "Серия и номер паспорта"],
            Section.Employees => ["ФИО", "Телефон", "Должность"],
            Section.Promotions => ["Название", "Скидка, %", "Начало · ДД.ММ.ГГГГ", "Окончание · ДД.ММ.ГГГГ"],
            Section.Services => ["Название", "Цена, ₽"],
            Section.Users => ["Логин", "Роль", "Владелец", row == null ? "Пароль" : "Новый пароль · пусто, чтобы оставить старый"],
            _ => []
        };
        Fields = names.Select((label, i) =>
        {
            var choices = data.Choices.GetValueOrDefault(i);
            string value = row?.Values[i] ?? "";
            return new Field { Label = label, Value = value, Choices = choices,
                Secret = section == Section.Users && i == 3,
                Selected = choices?.FirstOrDefault(x => x.Id.ToString() == value) };
        }).ToArray();
    }

    [RelayCommand]
    private void Save() => notice.Run(() =>
    {
        service.Save(section, Selected?.Id ?? 0, Fields.Select(f => f.Read()).ToArray());
        Load(section);
        notice.Message = "Запись сохранена.";
    });

    [RelayCommand]
    private void Delete() => notice.Run(() =>
    {
        if (Selected == null) return;
        if (!Deleting) { Deleting = true; return; }
        service.Delete(section, Selected.Id);
        Load(section);
        notice.Message = "Запись удалена.";
    });
}

