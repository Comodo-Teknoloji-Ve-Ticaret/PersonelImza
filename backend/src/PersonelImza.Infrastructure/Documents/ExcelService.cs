using ClosedXML.Excel;
using PersonelImza.Application;
using PersonelImza.Domain;

namespace PersonelImza.Infrastructure.Documents;

public class ExcelService : IExcelService
{
    private static readonly string[] Columns = ["Ad", "Soyad", "T.C. Kimlik No", "Cep Telefonu", "E-posta", "Görev", "Departman", "İşe Başlama Tarihi"];

    public byte[] EmployeeTemplate()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Personel");
        for (var i = 0; i < Columns.Length; i++) ws.Cell(1, i + 1).Value = Columns[i];
        ws.Row(1).Style.Font.Bold = true;
        ws.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#E1F3EE");
        object[] sample = ["Ayşe", "Örnek", "10000000146", "0532 123 45 67", "ayse@ornek.com", "Satış Temsilcisi", "Satış", new DateTime(2027, 1, 4)];
        for (var i = 0; i < sample.Length; i++) ws.Cell(2, i + 1).Value = XLCellValue.FromObject(sample[i]);
        ws.Cell(2, 8).Style.DateFormat.Format = "dd.MM.yyyy";
        ws.Column(3).Style.NumberFormat.Format = "@"; // T.C. kimlik metin olarak (baştaki sıfır ve bilimsel gösterim sorunu olmasın)
        ws.Column(4).Style.NumberFormat.Format = "@";
        ws.Columns().AdjustToContents();
        var note = wb.AddWorksheet("Açıklama");
        note.Cell(1, 1).Value = "İlk satır başlıktır, silmeyin. 2. satırdaki örneği silip kendi personelinizi yazın.";
        note.Cell(2, 1).Value = "Zorunlu: Ad, Soyad, Cep Telefonu. T.C. kimlik no mobil imza ve PDF'teki kimlik bandı için önerilir.";
        note.Cell(3, 1).Value = "Tarih biçimi: gg.aa.yyyy";
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public IReadOnlyList<ImportRow> ReadEmployees(byte[] xlsx)
    {
        using var ms = new MemoryStream(xlsx);
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheets.First();
        var header = ws.Row(1).CellsUsed().ToDictionary(c => Norm(c.GetString()), c => c.Address.ColumnNumber);
        int Col(params string[] names) => names.Select(Norm).Select(n => header.GetValueOrDefault(n)).FirstOrDefault(x => x > 0);
        var cFirst = Col("Ad", "Adı");
        var cLast = Col("Soyad", "Soyadı");
        var cPhone = Col("Cep Telefonu", "Telefon", "GSM");
        if (cFirst == 0 || cLast == 0 || cPhone == 0) throw new BadRequestException("Başlık satırında Ad, Soyad ve Cep Telefonu sütunları olmalı. Şablonu indirip kullanın.");
        var cTc = Col("T.C. Kimlik No", "TC Kimlik No", "TCKN", "T.C.");
        var cMail = Col("E-posta", "Eposta", "Email");
        var cPos = Col("Görev", "Pozisyon", "Unvan");
        var cDep = Col("Departman", "Bölüm");
        var cStart = Col("İşe Başlama Tarihi", "Başlama Tarihi", "İşe Giriş Tarihi");
        var rows = new List<ImportRow>();
        foreach (var row in ws.RowsUsed().Skip(1))
        {
            string? Get(int c) => c == 0 ? null : row.Cell(c).GetFormattedString().Trim() is { Length: > 0 } v ? v : null;
            if (Get(cFirst) is null && Get(cLast) is null && Get(cPhone) is null) continue;
            DateOnly? start = null;
            if (cStart > 0)
            {
                var cell = row.Cell(cStart);
                if (cell.DataType == XLDataType.DateTime) start = DateOnly.FromDateTime(cell.GetDateTime());
                else if (DateOnly.TryParseExact(cell.GetString().Trim(), ["dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd", "dd/MM/yyyy"], out var d)) start = d;
            }
            var tc = Get(cTc);
            if (tc is not null) tc = new string(tc.Where(char.IsAsciiDigit).ToArray());
            rows.Add(new ImportRow(row.RowNumber(), Get(cFirst), Get(cLast), tc, Get(cPhone), Get(cMail), Get(cPos), Get(cDep), start));
        }
        return rows;
    }

    public byte[] ProcessReport(ReportDto r)
    {
        using var wb = new XLWorkbook();
        var s = wb.AddWorksheet("Özet");
        var tr = DocumentServiceTime;
        s.Cell(1, 1).Value = "Dönem"; s.Cell(1, 2).Value = $"{r.From:dd.MM.yyyy} – {r.To:dd.MM.yyyy}";
        (string, object)[] lines = [("Gönderilen", r.Sent), ("Tamamlanan", r.Completed), ("Personelde bekleyen", r.Pending), ("İşveren imzası bekleyen", r.AwaitingEmployer),
            ("Reddedilen", r.Rejected), ("Ortalama tamamlanma (saat)", r.AvgHoursToComplete?.ToString("0.0") ?? "—")];
        for (var i = 0; i < lines.Length; i++) { s.Cell(i + 2, 1).Value = lines[i].Item1; s.Cell(i + 2, 2).Value = XLCellValue.FromObject(lines[i].Item2); }
        s.Column(1).Style.Font.Bold = true;
        s.Columns().AdjustToContents();

        var p = wb.AddWorksheet("Bekleyenler");
        string[] ph = ["Personel", "Görev", "Telefon", "Durum", "Onaylanan", "Toplam", "Bekleme (gün)", "Gönderim", "Son geçerlilik", "Link açıldı", "Hatırlatma", "Ret"];
        for (var i = 0; i < ph.Length; i++) p.Cell(1, i + 1).Value = ph[i];
        var row = 2;
        foreach (var x in r.PendingList)
        {
            object?[] v = [x.EmployeeName, x.Position, x.Phone, StatusLabel(x.Status), x.Done, x.Total, x.DaysWaiting, tr(x.SentAt), tr(x.ExpiresAt), x.Opened ? "Evet" : "Hayır", x.Reminders, x.Rejection];
            for (var i = 0; i < v.Length; i++) p.Cell(row, i + 1).Value = XLCellValue.FromObject(v[i]);
            row++;
        }
        p.Row(1).Style.Font.Bold = true;
        p.Columns().AdjustToContents();

        var d = wb.AddWorksheet("Belgeler");
        string[] dh = ["Kod", "Belge", "Gönderilen", "Onaylanan", "Reddedilen", "Ort. okuma (sn)"];
        for (var i = 0; i < dh.Length; i++) d.Cell(1, i + 1).Value = dh[i];
        row = 2;
        foreach (var x in r.Documents)
        {
            object?[] v = [x.Code, x.Title, x.Sent, x.Approved, x.Rejected, x.AvgReadSeconds];
            for (var i = 0; i < v.Length; i++) d.Cell(row, i + 1).Value = XLCellValue.FromObject(v[i]);
            row++;
        }
        d.Row(1).Style.Font.Bold = true;
        d.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static readonly Func<DateTime, string> DocumentServiceTime = utc => TimeZoneInfo.ConvertTimeFromUtc(utc, DocumentService.Turkey).ToString("dd.MM.yyyy HH:mm");

    private static string StatusLabel(ProcessStatus s) => s switch
    {
        ProcessStatus.Sent => "Gönderildi", ProcessStatus.Opened => "Link açıldı", ProcessStatus.InProgress => "Devam ediyor",
        ProcessStatus.AwaitingEmployer => "İşveren imzası bekliyor", ProcessStatus.Completed => "Tamamlandı", ProcessStatus.Cancelled => "İptal",
        ProcessStatus.Rejected => "Reddedildi", _ => s.ToString(),
    };

    private static string Norm(string s) => new string(s.Trim().ToLowerInvariant().Replace("ı", "i").Replace("i̇", "i").Where(char.IsLetterOrDigit).ToArray());
}
