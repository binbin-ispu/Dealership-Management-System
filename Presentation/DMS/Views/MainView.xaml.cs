using DMS.ViewModels;

namespace DMS.Views;

public partial class MainView : ContentPage
{
    public MainView(MainViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        vm.Navigated += screen =>
        {
            Body.Content = screen switch
            {
                Screen.Catalog => new CatalogView { BindingContext = vm.Catalog },
                Screen.Directory => new DirectoryView { BindingContext = vm.Directory },
                Screen.Order => new OrderView { BindingContext = vm.Order },
                Screen.History => new HistoryView { BindingContext = vm.Order },
                Screen.Reports => new ReportView { BindingContext = vm.Reports },
                _ => throw new ArgumentOutOfRangeException(nameof(screen))
            };
        };
    }
}

