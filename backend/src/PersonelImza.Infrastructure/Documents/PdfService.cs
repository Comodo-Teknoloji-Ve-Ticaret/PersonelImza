using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using PersonelImza.Application;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PersonelImza.Infrastructure.Documents;

/// <summary>
/// Tamamlanan süreç için tek PDF: 1) elektronik onay tutanağı (kim, neyi, ne zaman, hangi yöntemle, hangi IP'den),
/// 2) personelin onayladığı belgelerin tam metni ve her belgenin altında delil satırları.
/// </summary>
public class PdfService : IPdfService
{
    private static readonly string Ink = "#1B2430";
    private static readonly string Muted = "#5E6A79";
    private static readonly string Line = "#D9DFE6";
    private static readonly string Accent = "#0E7C66";

    static PdfService()
    {
        // Yıllık cirosu 1M USD altındaki şirketler için ücretsiz Community lisansı.
        QuestPDF.Settings.License = LicenseType.Community;
        GlobalFontSettings.FontResolver ??= new SystemFontResolver();
    }

    // ---------- Yüklenen PDF ----------

    public int Inspect(byte[] pdf)
    {
        try
        {
            using var ms = new MemoryStream(pdf);
            using var doc = PdfReader.Open(ms, PdfDocumentOpenMode.Import);
            if (doc.PageCount == 0) throw new BadRequestException("PDF'te sayfa yok.");
            if (doc.PageCount > 300) throw new BadRequestException("PDF en fazla 300 sayfa olabilir.");
            return doc.PageCount;
        }
        catch (BadRequestException) { throw; }
        catch (Exception ex) when (ex is PdfReaderException or InvalidOperationException or NotSupportedException or IOException or ArgumentException)
        {
            throw new BadRequestException("PDF açılamadı. Dosya bozuk veya parola korumalı olabilir; parolasız bir PDF yükleyin.");
        }
    }

    /// <summary>Her sayfanın altına beyaz zeminli ince bir kimlik bandı basar (sayfa içeriği değişmez, bandın altı kapanır).</summary>
    public byte[] StampIdentity(byte[] pdf, IdentityStamp s)
    {
        using var input = new MemoryStream(pdf);
        using var doc = PdfReader.Open(input, PdfDocumentOpenMode.Modify);
        var font = new XFont("Arial", 7.2, XFontStyleEx.Regular);
        var bold = new XFont("Arial", 7.2, XFontStyleEx.Bold);
        var left = $"{s.EmployeeName}  ·  T.C. Kimlik No: {s.NationalId}" + (string.IsNullOrEmpty(s.Position) ? "" : $"  ·  {s.Position}") +
                   (string.IsNullOrEmpty(s.StartDate) ? "" : $"  ·  İşe başlama: {s.StartDate}");
        for (var i = 0; i < doc.PageCount; i++)
        {
            var page = doc.Pages[i];
            using var g = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
            var w = g.PageSize.Width;
            var h = g.PageSize.Height;
            const double band = 16;
            g.DrawRectangle(new XSolidBrush(XColor.FromArgb(240, 255, 255, 255)), 0, h - band, w, band);
            g.DrawLine(new XPen(XColor.FromArgb(14, 124, 102), 0.6), 0, h - band, w, h - band);
            g.DrawString("Personel: ", bold, XBrushes.Black, new XRect(10, h - band, 60, band), XStringFormats.CenterLeft);
            g.DrawString(left, font, XBrushes.Black, new XRect(48, h - band, w - 200, band), XStringFormats.CenterLeft);
            g.DrawString($"{s.DocumentCode}  ·  Sayfa {i + 1}/{doc.PageCount}  ·  {s.SentDate}", font, XBrushes.DimGray,
                new XRect(w - 160, h - band, 150, band), XStringFormats.CenterRight);
        }
        using var output = new MemoryStream();
        doc.Save(output, false);
        return output.ToArray();
    }

    public byte[] ImagesToPdf(IReadOnlyList<byte[]> images, string title) => Document.Create(doc =>
    {
        for (var i = 0; i < images.Count; i++)
        {
            var img = images[i];
            var n = i + 1;
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted).FontFamily(Fonts.Arial, "Helvetica", "DejaVu Sans", "Liberation Sans"));
                page.Header().PaddingBottom(6).Text($"{title} · fotoğraf {n}/{images.Count}");
                page.Content().AlignCenter().AlignMiddle().Image(img).FitArea();
            });
        }
    }).GeneratePdf();

    /// <summary>Çizilen imzayı her sayfanın sağ altına, kimlik bandının hemen üstüne basar (onaylı dosya için).</summary>
    /// <summary>Yüklenen PDF'in her sayfasına: sağ alta personelin, sol alta işverenin imzası.</summary>
    private static byte[] StampSignature(byte[] pdf, byte[]? employee, byte[]? employer)
    {
        using var input = new MemoryStream(pdf);
        using var doc = PdfReader.Open(input, PdfDocumentOpenMode.Modify);
        using var empImg = employee is null ? null : XImage.FromStream(new MemoryStream(employee));
        using var bossImg = employer is null ? null : XImage.FromStream(new MemoryStream(employer));
        var label = new XFont("Arial", 6, XFontStyleEx.Regular);
        void Box(XGraphics g, XImage img, double x, double y, string text)
        {
            const double boxW = 96, boxH = 34;
            var scale = Math.Min(boxW / img.PointWidth, boxH / img.PointHeight);
            var iw = img.PointWidth * scale;
            var ih = img.PointHeight * scale;
            g.DrawRectangle(new XSolidBrush(XColor.FromArgb(225, 255, 255, 255)), x - 4, y - 2, boxW + 8, boxH + 12);
            g.DrawImage(img, x + (boxW - iw) / 2, y + (boxH - ih) / 2, iw, ih);
            g.DrawLine(new XPen(XColors.Gray, 0.4), x, y + boxH + 1, x + boxW, y + boxH + 1);
            g.DrawString(text, label, XBrushes.DimGray, new XRect(x, y + boxH + 1, boxW, 8), XStringFormats.Center);
        }
        for (var i = 0; i < doc.PageCount; i++)
        {
            using var g = XGraphics.FromPdfPage(doc.Pages[i], XGraphicsPdfPageOptions.Append);
            var y = g.PageSize.Height - 16 - 34 - 10;
            if (empImg is not null) Box(g, empImg, g.PageSize.Width - 96 - 12, y, "Personel imzası");
            if (bossImg is not null) Box(g, bossImg, 12, y, "İşveren imzası");
        }
        using var output = new MemoryStream();
        doc.Save(output, false);
        return output.ToArray();
    }

    /// <summary>Birden çok PDF'i sırayla tek dosyada birleştirir.</summary>
    private static byte[] Merge(IEnumerable<byte[]> parts)
    {
        using var output = new PdfDocument();
        foreach (var part in parts)
        {
            using var ms = new MemoryStream(part);
            using var src = PdfReader.Open(ms, PdfDocumentOpenMode.Import);
            for (var i = 0; i < src.PageCount; i++) output.AddPage(src.Pages[i]);
        }
        using var result = new MemoryStream();
        output.Save(result, false);
        return result.ToArray();
    }

    /// <summary>
    /// Onay tutanağı + metin belgeler (QuestPDF) ile şirketin PDF belgeleri (personele özel hali) ve ıslak imza taramaları tek dosyada.
    /// </summary>
    public byte[] Dossier(DossierModel m)
    {
        var parts = new List<byte[]> { TextDossier(m with { Documents = m.Documents.Where(d => d.Pdf is null).ToList() }, m) };
        foreach (var d in m.Documents)
        {
            if (d.Pdf is { } pdfDoc)
            {
                parts.Add(EvidenceSheet(m, d));
                parts.Add(m.HandSignature is not null || m.EmployerSignature is not null ? StampSignature(pdfDoc, m.HandSignature, m.EmployerSignature) : pdfDoc);
            }
            if (d.WetScan is { } scan) parts.Add(scan);
        }
        return parts.Count == 1 ? parts[0] : Merge(parts);
    }

    private byte[] EvidenceSheet(DossierModel m, DossierDocument d) => Document.Create(doc =>
        doc.Page(page =>
        {
            Setup(page);
            page.Header().Element(h => Header(h, m, $"{d.Code} · {d.Title}"));
            page.Content().PaddingTop(12).Column(col =>
            {
                col.Spacing(6);
                col.Item().Text(d.Title).FontSize(14).Bold();
                col.Item().Text($"Şirketin yüklediği PDF belge · sürüm {d.VersionNo} · yöntem: {d.Method}").FontColor(Muted);
                col.Item().Text("Belgenin personele gösterilen hali, her sayfasında personelin adı ve T.C. kimlik numarası basılı olarak bu sayfanın ardından gelir.");
                col.Item().PaddingTop(10).BorderTop(1).BorderColor(Accent).PaddingTop(8).Element(c => EvidenceBlock(c, d));
            });
            page.Footer().Element(f => Footer(f, m));
        })).GeneratePdf();

    private byte[] TextDossier(DossierModel m, DossierModel full) => Document.Create(doc =>
    {
        doc.Page(page =>
        {
            Setup(page);
            page.Header().Element(h => Header(h, m, "Elektronik onay tutanağı"));
            page.Content().PaddingTop(12).Column(col =>
            {
                col.Spacing(10);
                col.Item().Text("ELEKTRONİK ONAY VE İMZA TUTANAĞI").FontSize(15).Bold().FontColor(Ink);
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(c => { c.ConstantColumn(150); c.RelativeColumn(); });
                    void Row(string k, string v)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(4).Text(k).FontColor(Muted);
                        t.Cell().BorderBottom(0.5f).BorderColor(Line).PaddingVertical(4).Text(v);
                    }
                    Row("İşveren", m.CompanyName);
                    if (!string.IsNullOrEmpty(m.CompanyAddress)) Row("Adres", m.CompanyAddress);
                    Row("Personel", m.EmployeeName);
                    Row("T.C. kimlik no", m.NationalIdMasked);
                    Row("Doğrulanan telefon", m.Phone);
                    if (!string.IsNullOrEmpty(m.Position)) Row("Görevi", m.Position);
                    Row("Evrak seti", m.PackageName);
                    Row("Süreç no", m.ProcessId.ToString());
                    Row("Gönderim", Tr(m.SentAt));
                    Row("SMS ile kimlik doğrulama", m.VerifiedAt is { } v ? Tr(v) : "—");
                    Row("Tamamlanma", Tr(m.CompletedAt));
                });

                if (m.HandSignature is { } hand)
                {
                    col.Item().PaddingTop(4).Row(r =>
                    {
                        r.ConstantItem(150).Column(c2 =>
                        {
                            c2.Item().Text("Personelin imzası").FontSize(8).FontColor(Muted);
                            c2.Item().Height(60).Border(0.5f).BorderColor(Line).Padding(4).Image(hand).FitArea();
                        });
                        r.RelativeItem().PaddingLeft(12).AlignMiddle().Text(t =>
                        {
                            t.DefaultTextStyle(s => s.FontSize(8).FontColor(Muted));
                            t.Span($"Telefon ekranında parmakla çizildi: {(m.HandSignedAt is { } at ? Tr(at) : "—")}. ");
                            t.Span($"İmza görüntüsünün özeti (SHA-256): {m.HandSignatureHash}. ");
                            t.Span("Bu imza tüm belgelerin her sayfasına basılmıştır. Çizilen imza basit elektronik imzadır; güvenli elektronik imza (mobil imza / e-imza) yerine geçmez.");
                        });
                    });
                }

                if (m.EmployerSignature is { } boss)
                {
                    col.Item().PaddingTop(4).Row(r =>
                    {
                        r.ConstantItem(150).Column(c2 =>
                        {
                            c2.Item().Text("İşveren yetkilisinin imzası").FontSize(8).FontColor(Muted);
                            c2.Item().Height(60).Border(0.5f).BorderColor(Line).Padding(4).Image(boss).FitArea();
                        });
                        r.RelativeItem().PaddingLeft(12).AlignMiddle().Text($"{m.EmployerSignerName ?? "İşveren yetkilisi"} karşı onayda ekranda çizdi ve şifresiyle teyit etti. Bu imza tüm belgelerin her sayfasının sol altına basılmıştır.")
                            .FontSize(8).FontColor(Muted);
                    });
                }

                col.Item().PaddingTop(6).Text("Onaylanan belgeler").FontSize(12).Bold();
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(c => { c.ConstantColumn(52); c.RelativeColumn(3); c.RelativeColumn(2); c.RelativeColumn(3); });
                    t.Header(h =>
                    {
                        foreach (var s in new[] { "Kod", "Belge", "Yöntem", "Onay / imza" })
                            h.Cell().Background("#EEF2F5").Padding(4).Text(s).FontSize(8).Bold().FontColor(Muted);
                    });
                    foreach (var d in full.Documents)
                    {
                        t.Cell().BorderBottom(0.5f).BorderColor(Line).Padding(4).Text(d.Code).FontSize(8);
                        t.Cell().BorderBottom(0.5f).BorderColor(Line).Padding(4).Text($"{d.Title} (sürüm {d.VersionNo})").FontSize(8);
                        t.Cell().BorderBottom(0.5f).BorderColor(Line).Padding(4).Text(d.Method).FontSize(8);
                        t.Cell().BorderBottom(0.5f).BorderColor(Line).Padding(4).Text(string.Join("\n", d.Evidences.Select(e => $"{e.Role}: {Tr(e.At)}"))).FontSize(8);
                    }
                });

                col.Item().PaddingTop(8).Background("#F4F7F9").Padding(10).Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Muted));
                    t.Span("Bu tutanak sistem tarafından otomatik üretilmiştir. Her belgenin metni gönderim anında dondurulmuş ve SHA-256 özetiyle kaydedilmiştir. ");
                    t.Span("Personelin kimliği, kayıtlı cep telefonuna gönderilen tek kullanımlık kodla doğrulanmıştır. Mobil imza ve e-imza ile atılan imzalar ");
                    t.Span("5070 sayılı Elektronik İmza Kanunu kapsamında güvenli elektronik imzadır; diğer onaylar elektronik delil niteliğindedir.");
                    if (full.Documents.Any(d => d.Evidences.Any(e => e.Simulated)))
                        t.Span(" UYARI: Bu dosyada simülasyon ortamında atılmış, hukuki geçerliliği olmayan imzalar vardır.").Bold().FontColor("#B42318");
                });
            });
            page.Footer().Element(f => Footer(f, m));
        });

        foreach (var d in m.Documents)
        {
            doc.Page(page =>
            {
                Setup(page);
                page.Header().Element(h => Header(h, m, $"{d.Code} · {d.Title}"));
                page.Content().PaddingTop(12).Column(col =>
                {
                    col.Spacing(6);
                    col.Item().Text(d.Title).FontSize(14).Bold();
                    foreach (var block in Blocks(d.Content))
                    {
                        if (block.IsPageBreak) col.Item().PageBreak();
                        else if (block.Table is { } rows) col.Item().PaddingVertical(4).Element(c => TableBlock(c, rows));
                        else if (block.IsHeading) col.Item().PaddingTop(6).Text(block.Text).Bold().FontSize(10.5f);
                        else col.Item().Text(block.Text).LineHeight(1.35f);
                    }
                    col.Item().PaddingTop(14).BorderTop(1).BorderColor(Accent).PaddingTop(8).Element(c => EvidenceBlock(c, d));
                });
                page.Footer().Element(f => Footer(f, m));
            });
        }
    }).GeneratePdf();

    private static void EvidenceBlock(IContainer c, DossierDocument d) => c.Column(ev =>
    {
        ev.Spacing(3);
        ev.Item().Text($"Belge özeti (SHA-256): {d.ContentHash}").FontSize(7).FontColor(Muted);
        foreach (var e in d.Evidences)
        {
            ev.Item().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(8.5f));
                t.Span($"{e.Role}: ").Bold();
                t.Span($"{e.Signer} · {e.Method} · {Tr(e.At)}");
                if (e.Ip is not null) t.Span($" · IP {e.Ip}").FontColor(Muted);
                if (e.Certificate is not null) t.Span($"\nSertifika: {e.Certificate}").FontSize(7).FontColor(Muted);
                if (e.Simulated) t.Span("  [SİMÜLASYON]").FontColor("#B42318").Bold();
            });
        }
        if (d.WetNote is not null) ev.Item().Text($"Islak imza: {d.WetNote}").FontSize(8.5f);
        if (d.WetScan is not null) ev.Item().Text("Islak imzalı nüshanın fotoğrafları bu dosyanın ilgili bölümünde yer alır.").FontSize(8.5f).FontColor(Muted);
    });

    private static void Setup(PageDescriptor page)
    {
        page.Size(PageSizes.A4);
        page.Margin(42);
        page.DefaultTextStyle(s => s.FontSize(9.5f).FontColor(Ink).FontFamily(Fonts.Arial, "Helvetica", "DejaVu Sans", "Liberation Sans"));
    }

    private static void Header(IContainer c, DossierModel m, string right) =>
        c.BorderBottom(0.5f).BorderColor(Line).PaddingBottom(6).Row(r =>
        {
            r.RelativeItem().Text(m.CompanyName).FontSize(8).FontColor(Muted);
            r.RelativeItem().AlignRight().Text(right).FontSize(8).FontColor(Muted);
        });

    private static void Footer(IContainer c, DossierModel m) =>
        c.Row(r =>
        {
            // Sol alt: işveren imzası; orta: personel imzası; sağ: sayfa no.
            if (m.EmployerSignature is { } boss)
                r.ConstantItem(110).Column(col =>
                {
                    col.Item().Height(30).AlignCenter().Image(boss).FitArea();
                    col.Item().BorderTop(0.5f).BorderColor(Line).AlignCenter().Text(m.EmployerSignerName is { } n ? $"İşveren imzası · {n}" : "İşveren imzası").FontSize(6).FontColor(Muted);
                });
            r.RelativeItem().AlignBottom().PaddingLeft(m.EmployerSignature is null ? 0 : 8).Text($"{m.EmployeeName} · süreç {m.ProcessId.ToString()[..8]}").FontSize(7).FontColor(Muted);
            if (m.HandSignature is { } sig)
                r.ConstantItem(110).Column(col =>
                {
                    col.Item().Height(30).AlignCenter().Image(sig).FitArea();
                    col.Item().BorderTop(0.5f).BorderColor(Line).AlignCenter().Text("Personel imzası").FontSize(6).FontColor(Muted);
                });
            r.RelativeItem().AlignRight().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(7).FontColor(Muted));
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        });

    private record Block(string Text, bool IsHeading, bool IsPageBreak, List<string[]>? Table = null);

    /// <summary>"| a | b |" satırları tablo olur; ilk satır başlıktır.</summary>
    private static void TableBlock(IContainer c, List<string[]> rows)
    {
        var cols = rows.Max(r => r.Length);
        c.Table(t =>
        {
            t.ColumnsDefinition(cd =>
            {
                for (var i = 0; i < cols; i++)
                {
                    // Kısa sütunlar (No, tutar) dar; metin sütunları geniş.
                    var max = rows.Skip(1).Select(r => i < r.Length ? r[i].Length : 0).DefaultIfEmpty(0).Max();
                    if (max <= 4) cd.ConstantColumn(34); else if (max <= 16) cd.RelativeColumn(1); else cd.RelativeColumn(3);
                }
            });
            for (var r = 0; r < rows.Count; r++)
                for (var i = 0; i < cols; i++)
                {
                    var text = i < rows[r].Length ? rows[r][i] : "";
                    var cell = t.Cell().Border(0.5f).BorderColor(Line).Background(r == 0 ? "#EEF2F5" : "#FFFFFF").Padding(3);
                    if (r == 0) cell.Text(text).FontSize(8).Bold();
                    else cell.Text(text).FontSize(8).LineHeight(1.25f);
                }
        });
    }

    private static IEnumerable<Block> Blocks(string content)
    {
        var para = new List<string>();
        List<string[]>? table = null;
        foreach (var raw in content.Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.TrimStart().StartsWith('|'))
            {
                if (para.Count > 0) { yield return new Block(string.Join("\n", para), false, false); para.Clear(); }
                table ??= [];
                table.Add(line.Trim().Trim('|').Split('|').Select(x => x.Trim()).ToArray());
                continue;
            }
            if (table is not null) { yield return new Block("", false, false, table); table = null; }
            if (line.Trim() == Domain.DocumentText.PageBreak || line.StartsWith("## ") || line.Length == 0)
            {
                if (para.Count > 0) { yield return new Block(string.Join("\n", para), false, false); para.Clear(); }
                if (line.StartsWith("## ")) yield return new Block(line[3..], true, false);
                else if (line.Trim() == Domain.DocumentText.PageBreak) yield return new Block("", false, true);
                continue;
            }
            para.Add(line.Trim());
        }
        if (table is not null) yield return new Block("", false, false, table);
        if (para.Count > 0) yield return new Block(string.Join("\n", para), false, false);
    }

    private static string Tr(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, DocumentService.Turkey).ToString("dd.MM.yyyy HH:mm:ss") + " (TSİ)";

    /// <summary>
    /// PDFsharp için yazı tipi: Windows'ta Arial, macOS'ta Arial (Supplemental), Linux'ta DejaVu / Liberation.
    /// Türkçe karakterlerin tamamı bu yazı tiplerinde bulunur.
    /// </summary>
    private sealed class SystemFontResolver : IFontResolver
    {
        private static readonly string[] Regular =
        [
            @"C:\Windows\Fonts\arial.ttf", "/System/Library/Fonts/Supplemental/Arial.ttf", "/Library/Fonts/Arial.ttf",
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
        ];
        private static readonly string[] Bold =
        [
            @"C:\Windows\Fonts\arialbd.ttf", "/System/Library/Fonts/Supplemental/Arial Bold.ttf", "/Library/Fonts/Arial Bold.ttf",
            "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
        ];

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) => new(isBold ? "pi-bold" : "pi-regular");

        public byte[] GetFont(string faceName)
        {
            var candidates = faceName == "pi-bold" ? Bold.Concat(Regular) : Regular;
            var path = candidates.FirstOrDefault(File.Exists)
                       ?? throw new InvalidOperationException("PDF kimlik bandı için yazı tipi bulunamadı (Arial veya DejaVu Sans kurulu olmalı).");
            return File.ReadAllBytes(path);
        }
    }
}
