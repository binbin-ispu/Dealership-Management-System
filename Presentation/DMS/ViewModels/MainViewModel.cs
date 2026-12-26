using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Interfaces.DTO;
using Interfaces.Services;

namespace DMS.ViewModels;

public partial class Notice : ObservableObject
{
    [ObservableProperty] public partial string Message { get; set; } = "";

    public void Run(Action action)
    {
        Message = "";
        try { action(); }
        catch (Exception e)
        {
            if (e is FormatException or OverflowException)
            {
                Message = "Проверьте формат чисел и заполнение обязательных полей.";
                return;
            }
            Message = e is System.Data.Common.DbException
                ? "Нет связи с DMSDb. Проверьте сервер SQL, права Windows и appsettings.json. " + e.Message.Split('\n')[0]
                : e.Message;
        }
    }
}

public enum Screen { Catalog, Directory, Order, History, Reports }

public sealed partial class MainViewModel(IAuthService auth, IDatabaseService database, Notice notice,
    CatalogViewModel catalog, DirectoryViewModel directory, OrderViewModel order, ReportViewModel reports) : ObservableObject
{
    public Notice Notice => notice;
    public CatalogViewModel Catalog => catalog;
    public DirectoryViewModel Directory => directory;
    public OrderViewModel Order => order;
    public ReportViewModel Reports => reports;
    public event Action<Screen>? Navigated;

    [ObservableProperty] public partial bool SignedIn { get; set; }
    [ObservableProperty] public partial bool Registering { get; set; }
    [ObservableProperty] public partial bool Manager { get; set; }
    [ObservableProperty] public partial bool Staff { get; set; }
    [ObservableProperty] public partial bool Admin { get; set; }
    [ObservableProperty] public partial string Name { get; set; } = "";
    [ObservableProperty] public partial string Title { get; set; } = "Каталог";
    [ObservableProperty] public partial string Login { get; set; } = "";
    [ObservableProperty] public partial string Password { get; set; } = "";
    [ObservableProperty] public partial string FullName { get; set; } = "";
    [ObservableProperty] public partial string Phone { get; set; } = "";
    [ObservableProperty] public partial string Passport { get; set; } = "";
    private bool initialized;

    [RelayCommand]
    private void ToggleRegistration()
    {
        Registering = !Registering;
        Notice.Message = "";
        Password = "";
    }

    [RelayCommand]
    private void Enter() => Notice.Run(() =>
    {
        if (!initialized)
        {
            database.Initialize();
            initialized = true;
        }
        if (Registering)
        {
            auth.Register(FullName, Phone, Passport, Login, Password);
            Registering = false;
            FullName = Phone = Passport = Password = "";
            Notice.Message = "Регистрация завершена. Введите пароль для входа.";
            return;
        }
        var account = auth.SignIn(Login, Password);
        Password = "";
        Name = account.Name;
        Admin = account.Role == Access.Admin;
        Manager = account.Role == Access.Manager;
        Staff = Admin || Manager;
        Open("Каталог");
        SignedIn = true;
    });

    [RelayCommand]
    private void Exit()
    {
        auth.SignOut();
        SignedIn = Manager = Admin = Staff = false;
        Name = Login = Password = FullName = Phone = Passport = Notice.Message = "";
        Order.Clear();
        Directory.Clear();
        Reports.Clear();
    }

    [RelayCommand]
    private void Theme()
    {
        var app = Application.Current!;

        app.UserAppTheme = app.RequestedTheme == AppTheme.Dark
            ? AppTheme.Light
            : AppTheme.Dark;
    }

    [RelayCommand]
    private void Open(string target) => Notice.Run(() =>
    {
        Screen screen;
        switch (target)
        {
            case "Каталог": Catalog.Load(); screen = Screen.Catalog; break;
            case "Новая сделка": Order.Load(); screen = Screen.Order; break;
            case "История сделок": Order.LoadHistory(); screen = Screen.History; break;
            case "Отчёты": Reports.Load(); screen = Screen.Reports; break;
            default:
                Directory.Load(target switch
                {
                    "Автомобили" => Section.Cars, "Клиенты" => Section.Clients,
                    "Сотрудники" => Section.Employees, "Пользователи" => Section.Users,
                    "Марки" => Section.Brands, "Модели" => Section.Models,
                    "Комплектации" => Section.Trims, "Акции" => Section.Promotions,
                    "Услуги" => Section.Services, _ => throw new InvalidOperationException()
                });
                screen = Screen.Directory;
                break;
        }
        Title = target;
        Navigated?.Invoke(screen);
    });
}


