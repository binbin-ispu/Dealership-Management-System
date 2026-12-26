using System.Diagnostics;
using Interfaces.DTO;
using Interfaces.Services;

namespace DMS;

public sealed class PdfDocuments(ICreditService credit)
{
    public async Task<string> Export(Sale sale)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "DMS", $"Заказ-{sale.Id}", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        // В фоновом потоке только отрисовка уже сохранённого снимка. Контекст EF здесь не нужен.
        await Task.Run(() => WriteDocuments(folder, sale));
        Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        return folder;
    }

    private void WriteDocuments(string folder, Sale sale)
    {
        var r = sale.Receipt;
        var q = r.Quote;
        string vehicle = $"{r.Car.Title} · {r.Car.Trim} · VIN {r.Car.Vin}\n{r.Car.Info}\n{r.Car.Specs}";
        void Write(string title, Action<PdfSheet> body)
        {
            using var page = new PdfSheet(title, $"DMS      Заказ № {sale.Id}        {sale.Date:dd.MM.yyyy HH:mm}");
            page.Text($"Продавец · {r.Dealer}\n{r.Details}\nМенеджер · {r.Manager}");
            page.Text($"Покупатель · {r.Client}\nПаспорт {r.Passport} · Телефон {r.Phone}");
            body(page);
            page.Signatures();
            page.Save(Path.Combine(folder, title + ".pdf"));
        }

        Write("Договор купли-продажи", p =>
        {
            p.Text("Продавец обязуется передать в собственность покупателя, а покупатель принять указанный автомобиль на согласованных условиях.");
            p.Text(vehicle, true);
            p.Price("Автомобиль", q.Price);
            foreach (var s in r.Services) p.Price(s.Name, s.Price);
            if (r.Promotion != null) p.Price($"{r.Promotion} · {q.Percent:G29} %", -q.Discount);
            if (r.Exchange != null) p.Price("Зачтено по трейд-ин", q.Forfeited - q.TradeIn);
            p.Price("Итоговая стоимость", q.Total, true);
            p.Text(q.Loan is { } l
                ? $"Взнос {l.DownPayment:N2} ₽. Сумма кредита {l.Principal:N2} ₽. Ставка {l.Rate:G29} % годовых, срок {l.Months} мес."
                : "Покупка без кредита.");
            p.Text("Передача автомобиля оформляется отдельным актом. Договор составлен в двух экземплярах, по одному для каждой стороны.");
        });

        Write("Акт приёма-передачи", p =>
        {
            p.Text("Продавец передал, а покупатель принял автомобиль по договору купли-продажи.");
            p.Text(vehicle, true);
            p.Text("Комплект ключей и документы на автомобиль переданы покупателю.");
            p.Text("Замечания сторон ______________________________________________");
        });

        if (r.Exchange is { } t)
            Write("Акт приёма по трейд-ин", p =>
            {
                p.Text($"Покупатель передал, а автосалон принял автомобиль {t.Car}, {t.Year} года выпуска, пробег {t.Mileage:N0} км.");
                p.Price("Оценочная стоимость", t.Value);
                p.Price("Зачтено в счёт покупки", t.Value - q.Forfeited, true);
                p.Price("Неиспользованная разница без выплаты", q.Forfeited);
                p.Text("Приобретаемый автомобиль", true);
                p.Text(vehicle);
            });

        if (q.Loan is { } loan)
            Write("График платежей", p =>
            {
                var rows = credit.Schedule(loan);
                p.Text($"Сумма кредита {loan.Principal:N2} ₽ · Взнос {loan.DownPayment:N2} ₽\nСтавка {loan.Rate:G29} % годовых · {loan.Months} мес. · Суммы в рублях");
                foreach (var row in rows) p.PaymentRow(row);
                p.Price("Проценты", rows.Sum(x => x.Interest));
                p.Price("К выплате по кредиту", rows.Sum(x => x.Amount), true);
            });
    }
}
