using DMS.ViewModels;
using Interfaces.DTO;

namespace DMS.Views;

public partial class ReportView : ContentView
{
    public ReportView()
    {
        InitializeComponent();
        SetBinding(ResultProperty, new Binding("Result"));
    }

    public static readonly BindableProperty ResultProperty = BindableProperty.Create(
        "Result", typeof(Report), typeof(ReportView), null, propertyChanged: (v, _, value) =>
            ((ReportView)v).Render(value as Report));

    private void Render(Report? report)
    {
        Table.Clear();
        if (report == null) return;
        AddRow(report.Headers, true);
        foreach (var row in report.Rows) AddRow(row, false);
        if (report.Rows.Count == 0) Table.Add(new Label { Text = "Нет данных по заданным условиям.", Padding = 16 });
    }

    private void AddRow(string[] cells, bool header)
    {
        var grid = new Grid();
        for (int i = 0; i < cells.Length; i++)
        {
            int width = cells.Length switch
            {
                5 => new[] { 90, 110, 210, 170, 160 }[i],
                4 => new[] { 220, 210, 90, 180 }[i],
                _ => new[] { 275, 110, 220 }[i]
            };
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(width)));
            var cell = new Label { Text = cells[i], Padding = new Thickness(9, 12),
                HorizontalTextAlignment = i == cells.Length - 1 ? TextAlignment.End : TextAlignment.Start };
            if (header)
            {
                cell.BackgroundColor = Color.FromArgb("#13665D");
                cell.TextColor = Colors.White;
                cell.FontAttributes = FontAttributes.Bold;
            }
            grid.Add(cell, i);
        }
        Table.Add(grid);
        Table.Add(new BoxView { HeightRequest = 1, Color = Colors.SlateGray, Opacity = 0.25 });
    }
}

