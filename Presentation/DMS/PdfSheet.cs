using System.Drawing.Imaging;
using System.Text;
using Interfaces.DTO;
using Gdi = System.Drawing;

namespace DMS;

// Листы A4 при 200 dpi. В PDF помещаем готовые страницы JPEG,
// чтобы кириллица и знак рубля одинаково печатались на других компьютерах.
internal sealed class PdfSheet : IDisposable
{
    private const int Width = 1654, Height = 2339, Left = 134, Area = Width - Left * 2;
    private readonly Gdi.Bitmap bitmap = new(Width, Height);
    private readonly Gdi.Graphics canvas;
    private readonly Gdi.Font normal = new("Segoe UI", 30, Gdi.GraphicsUnit.Pixel);
    private readonly Gdi.Font bold = new("Segoe UI", 30, Gdi.FontStyle.Bold, Gdi.GraphicsUnit.Pixel);
    private readonly Gdi.Font large = new("Segoe UI", 53, Gdi.FontStyle.Bold, Gdi.GraphicsUnit.Pixel);
    private readonly Gdi.Font small = new("Segoe UI", 24, Gdi.GraphicsUnit.Pixel);
    private readonly Gdi.SolidBrush ink = new(Gdi.Color.FromArgb(20, 45, 61));
    private readonly Gdi.SolidBrush teal = new(Gdi.Color.FromArgb(17, 104, 94));
    private readonly Gdi.SolidBrush pale = new(Gdi.Color.FromArgb(224, 241, 239));
    private readonly Gdi.StringFormat right = new() { Alignment = Gdi.StringAlignment.Far };
    private readonly List<byte[]> pages = [];
    private readonly string title, header;
    private int y;

    public PdfSheet(string title, string header)
    {
        this.title = title;
        this.header = header;
        canvas = Gdi.Graphics.FromImage(bitmap);
        canvas.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        StartPage();
    }

    private void StartPage()
    {
        canvas.Clear(Gdi.Color.White);
        canvas.DrawString(header, bold, teal, Left, 100);
        canvas.FillRectangle(teal, Left, 163, Area, 6);
        canvas.DrawString(title, large, ink, Left, 193);
        canvas.DrawString($"Учебный образец        {pages.Count + 1}", small, teal, Left, Height - 103);
        y = 300;
    }

    private void FinishPage()
    {
        using var ms = new MemoryStream();
        using var settings = new EncoderParameters(1);
        settings.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 93L);
        bitmap.Save(ms, ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg"), settings);
        pages.Add(ms.ToArray());
    }

    private void EnsureSpace(int size)
    {
        if (y + size <= Height - 160) return;
        FinishPage();
        StartPage();
    }

    public void Text(string text, bool strong = false)
    {
        var font = strong ? bold : normal;
        int size = (int)Math.Ceiling(canvas.MeasureString(text, font, Area).Height) + 12;
        EnsureSpace(size);
        canvas.DrawString(text, font, ink, new Gdi.RectangleF(Left, y, Area, size));
        y += size + 24;
    }

    public void Price(string label, decimal amount, bool strong = false)
    {
        var font = strong ? bold : normal;
        int size = (int)Math.Ceiling(canvas.MeasureString(label, font, Area - 455).Height) + 26;
        EnsureSpace(size);
        if (strong) canvas.FillRectangle(pale, Left, y, Area, size);
        canvas.DrawString(label, font, ink, new Gdi.RectangleF(Left + 10, y + 8, Area - 455, size));
        canvas.DrawString($"{amount:N2} ₽", font, ink, new Gdi.RectangleF(Left + Area - 440, y + 8, 430, size), right);
        y += size;
        canvas.FillRectangle(pale, Left, y, Area, 2);
        y += strong ? 25 : 4;
    }

    public void PaymentRow(Payment p)
    {
        EnsureSpace(p.Number == 1 ? 112 : 56);
        if (p.Number == 1 || y == 300)
            Line(["Месяц", "Основной долг", "Проценты", "Платёж", "Остаток"], true);
        Line([$"{p.Number}", $"{p.Principal:N2}", $"{p.Interest:N2}", $"{p.Amount:N2}", $"{p.Balance:N2}"], false);
    }

    private void Line(string[] cells, bool heading)
    {
        if (heading) canvas.FillRectangle(pale, Left, y, Area, 54);
        for (int i = 0; i < cells.Length; i++)
            canvas.DrawString(cells[i], small, ink, new Gdi.RectangleF(Left + (i == 0 ? 0 : 120 + (i - 1) * 315),
                y + 8, i == 0 ? 100 : 305, 48), right);
        y += 56;
        canvas.FillRectangle(pale, Left, y, Area, 2);
    }

    public void Signatures()
    {
        EnsureSpace(140);
        y += 70;
        Text("Продавец ____________________                       Покупатель ____________________");
    }

    public void Save(string path)
    {
        FinishPage();
        using var file = File.Create(path);
        var offsets = new List<long> { 0 };
        void Put(string s) => file.Write(Encoding.ASCII.GetBytes(s));
        void Begin()
        {
            offsets.Add(file.Position);
            Put($"{offsets.Count - 1} 0 obj\n");
        }
        Put("%PDF-1.4\n");
        Begin();
        Put("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Begin();
        string kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(i => $"{3 + i * 3} 0 R"));
        Put($"<< /Type /Pages /Count {pages.Count} /Kids [{kids}] >>\nendobj\n");
        foreach (var image in pages)
        {
            int id = offsets.Count;
            Begin();
            Put($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /XObject << /Im {id+2} 0 R >> >> /Contents {id+1} 0 R >>\nendobj\n");
            Begin();
            const string draw = "q 595 0 0 842 0 0 cm /Im Do Q\n";
            Put($"<< /Length {draw.Length} >>\nstream\n{draw}endstream\nendobj\n");
            Begin();
            Put($"<< /Type /XObject /Subtype /Image /Width {Width} /Height {Height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {image.Length} >>\nstream\n");
            file.Write(image);
            Put("\nendstream\nendobj\n");
        }
        long xref = file.Position;
        Put($"xref\n0 {offsets.Count}\n0000000000 65535 f \n");
        foreach (long offset in offsets.Skip(1)) Put($"{offset:D10} 00000 n \n");
        Put($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
    }

    public void Dispose()
    {
        canvas.Dispose();
        bitmap.Dispose();
        normal.Dispose();
        bold.Dispose();
        large.Dispose();
        small.Dispose();
        ink.Dispose();
        teal.Dispose();
        pale.Dispose();
        right.Dispose();
    }
}
