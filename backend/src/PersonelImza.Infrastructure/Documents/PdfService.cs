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
    }

    public byte[] Dossier(DossierModel m) => Document.Create(doc =>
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

                col.Item().PaddingTop(6).Text("Onaylanan belgeler").FontSize(12).Bold();
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(c => { c.ConstantColumn(52); c.RelativeColumn(3); c.RelativeColumn(2); c.RelativeColumn(3); });
                    t.Header(h =>
                    {
                        foreach (var s in new[] { "Kod", "Belge", "Yöntem", "Onay / imza" })
                            h.Cell().Background("#EEF2F5").Padding(4).Text(s).FontSize(8).Bold().FontColor(Muted);
                    });
                    foreach (var d in m.Documents)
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
                    if (m.Documents.Any(d => d.Evidences.Any(e => e.Simulated)))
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
                        else if (block.IsHeading) col.Item().PaddingTop(6).Text(block.Text).Bold().FontSize(10.5f);
                        else col.Item().Text(block.Text).LineHeight(1.35f);
                    }
                    col.Item().PaddingTop(14).BorderTop(1).BorderColor(Accent).PaddingTop(8).Column(ev =>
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
                    });
                });
                page.Footer().Element(f => Footer(f, m));
            });
        }
    }).GeneratePdf();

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
            r.RelativeItem().Text($"{m.EmployeeName} · süreç {m.ProcessId.ToString()[..8]}").FontSize(7).FontColor(Muted);
            r.RelativeItem().AlignRight().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(7).FontColor(Muted));
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        });

    private record Block(string Text, bool IsHeading, bool IsPageBreak);

    private static IEnumerable<Block> Blocks(string content)
    {
        var para = new List<string>();
        foreach (var raw in content.Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.Trim() == Domain.DocumentText.PageBreak || line.StartsWith("## ") || line.Length == 0)
            {
                if (para.Count > 0) { yield return new Block(string.Join(" ", para), false, false); para.Clear(); }
                if (line.StartsWith("## ")) yield return new Block(line[3..], true, false);
                continue;
            }
            para.Add(line.Trim());
        }
        if (para.Count > 0) yield return new Block(string.Join(" ", para), false, false);
    }

    private static string Tr(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, DocumentService.Turkey).ToString("dd.MM.yyyy HH:mm:ss") + " (TSİ)";
}
