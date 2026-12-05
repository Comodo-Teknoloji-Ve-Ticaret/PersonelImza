using System.Text;

namespace PersonelImza.Domain;

public static class Phone
{
    /// <summary>Türkiye cep numarasını 905XXXXXXXXX biçimine çevirir; geçersizse null.</summary>
    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var d = new string(raw.Where(char.IsAsciiDigit).ToArray());
        if (d.StartsWith("0090")) d = d[2..];
        if (d.Length == 10 && d[0] == '5') d = "90" + d;
        else if (d.Length == 11 && d.StartsWith("05")) d = "9" + d;
        return d.Length == 12 && d.StartsWith("905") ? d : null;
    }

    /// <summary>905321234567 → 0532 *** ** 67</summary>
    public static string Mask(string? normalized) =>
        normalized is { Length: 12 } p ? $"0{p[2..5]} *** ** {p[10..]}" : "***";

    public static string Display(string? normalized) =>
        normalized is { Length: 12 } p ? $"0{p[2..5]} {p[5..8]} {p[8..10]} {p[10..]}" : normalized ?? "";
}

public static class NationalId
{
    /// <summary>T.C. kimlik numarası algoritma kontrolü.</summary>
    public static bool IsValid(string? s)
    {
        if (s is not { Length: 11 } || s[0] == '0' || !s.All(char.IsAsciiDigit)) return false;
        var d = s.Select(c => c - '0').ToArray();
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var d10 = ((odd * 7 - even) % 10 + 10) % 10;
        var d11 = (d.Take(10).Sum()) % 10;
        return d[9] == d10 && d[10] == d11;
    }

    public static string Mask(string? last2) => last2 is null ? "—" : $"*********{last2}";
}

public static class Methods
{
    public static string Label(SignatureMethod m) => m switch
    {
        SignatureMethod.Approval => "Okudum, onaylıyorum",
        SignatureMethod.SmsOtp => "SMS kodlu onay",
        SignatureMethod.MobileSignature => "Mobil imza",
        SignatureMethod.ESignature => "E-imza",
        SignatureMethod.WetSignature => "Islak imza",
        _ => m.ToString(),
    };

    /// <summary>5070 sayılı Kanun md. 5'e göre elle atılan imzayla eşdeğer olanlar.</summary>
    public static bool IsQualified(SignatureMethod m) => m is SignatureMethod.MobileSignature or SignatureMethod.ESignature or SignatureMethod.WetSignature;
}

/// <summary>Belge metni biçimi: "## Başlık", boş satırla ayrılmış paragraflar, sayfa ayırıcı "---sayfa---", {{alan}} yer tutucuları.</summary>
public static class DocumentText
{
    public const string PageBreak = "---sayfa---";

    public static readonly IReadOnlyList<(string Key, string Label)> Fields =
    [
        ("ad_soyad", "Personelin adı soyadı"),
        ("tckn", "T.C. kimlik no (maskeli)"),
        ("telefon", "Personel telefonu"),
        ("pozisyon", "Görevi"),
        ("departman", "Departmanı"),
        ("ise_baslama", "İşe başlama tarihi"),
        ("sirket_unvani", "Şirketin ticari unvanı"),
        ("sirket_adresi", "Şirket adresi"),
        ("vergi_no", "Vergi numarası"),
        ("bugun", "Gönderim tarihi"),
    ];

    public static string Render(string template, IReadOnlyDictionary<string, string> values)
    {
        var sb = new StringBuilder(template.Length + 256);
        var i = 0;
        while (i < template.Length)
        {
            var open = template.IndexOf("{{", i, StringComparison.Ordinal);
            if (open < 0) { sb.Append(template, i, template.Length - i); break; }
            var close = template.IndexOf("}}", open + 2, StringComparison.Ordinal);
            if (close < 0) { sb.Append(template, i, template.Length - i); break; }
            sb.Append(template, i, open - i);
            var key = template[(open + 2)..close].Trim();
            sb.Append(values.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : "……");
            i = close + 2;
        }
        return sb.ToString().Replace("\r\n", "\n").Trim();
    }

    public static int PageCount(string content) =>
        content.Split('\n').Count(l => l.Trim() == PageBreak) + 1;

    public static IEnumerable<string> UnknownFields(string template)
    {
        var known = Fields.Select(f => f.Key).ToHashSet();
        var i = 0;
        while ((i = template.IndexOf("{{", i, StringComparison.Ordinal)) >= 0)
        {
            var close = template.IndexOf("}}", i + 2, StringComparison.Ordinal);
            if (close < 0) yield break;
            var key = template[(i + 2)..close].Trim();
            if (!known.Contains(key)) yield return key;
            i = close + 2;
        }
    }
}

/// <summary>
/// Personelin imza sırasında dolduracağı alanlar: [[Etiket]], çok satırlı için [[Etiket|uzun]], tarih için [[Etiket|tarih]] (gg.aa.yyyy),
/// sistemdeki bilgiyle ön doldurma için [[Etiket=ad_soyad]]. Aynı etiket tüm belgelerde tek kez sorulur.
/// </summary>
public static class FormFields
{
    public record Field(string Label, bool Multiline, string? Prefill, bool IsDate = false);

    public const int MaxLength = 300;
    public const int MaxLongLength = 1000;

    private static readonly System.Text.RegularExpressions.Regex Marker = new(@"\[\[([^\[\]\|=]{1,80})(\|(?:uzun|tarih))?(=[a-z_]{1,30})?\]\]", System.Text.RegularExpressions.RegexOptions.Compiled);

    public static IReadOnlyList<Field> Parse(string? content)
    {
        var list = new List<Field>();
        if (string.IsNullOrEmpty(content)) return list;
        foreach (System.Text.RegularExpressions.Match m in Marker.Matches(content))
        {
            var label = m.Groups[1].Value.Trim();
            if (label.Length == 0 || list.Any(f => f.Label == label)) continue;
            list.Add(new Field(label, m.Groups[2].Value == "|uzun", m.Groups[3].Success ? m.Groups[3].Value[1..] : null, m.Groups[2].Value == "|tarih"));
        }
        return list;
    }

    public static bool HasFields(string? content) => !string.IsNullOrEmpty(content) && Marker.IsMatch(content);

    /// <summary>Değeri olan alanlar yazılır; eksik olanlar boş çizgi olarak kalır.</summary>
    public static string Fill(string content, IReadOnlyDictionary<string, string> values) =>
        Marker.Replace(content, m => values.TryGetValue(m.Groups[1].Value.Trim(), out var v) && !string.IsNullOrWhiteSpace(v)
            ? (m.Groups[2].Value == "|uzun" ? v.Trim() : v.Trim().ReplaceLineEndings(" "))
            : "________________");
}

/// <summary>Bilgi formunun yanında personelden istenen zorunlu belgeler. Hepsi yüklenmeden belgelere geçilemez.</summary>
public static class RequiredUploads
{
    public record Item(string Key, string Label);
    public static readonly IReadOnlyList<Item> All =
    [
        new("sabika", "Sabıka kaydı"),
        new("nufus", "Nüfus cüzdanı örneği"),
        new("ikametgah", "İkametgâh belgesi"),
        new("ehliyet", "Ehliyet"),
        new("kimlik", "Kimlik kartı"),
    ];
    public const int MaxBytes = 10 * 1024 * 1024;
    public static Item? Find(string? key) => All.FirstOrDefault(i => i.Key == key);
    /// <summary>Dosya adı "anahtar-..." biçimindedir; anahtar buradan geri okunur.</summary>
    public static string? KeyOf(string fileName) => All.FirstOrDefault(i => fileName.StartsWith(i.Key + "-", StringComparison.Ordinal))?.Key;
    public static string? ContentType(byte[] b) =>
        b.Length > 4 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF ? "image/jpeg"
        : b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 ? "image/png"
        : b.Length > 5 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46 && b[4] == 0x2D ? "application/pdf"
        : null;
}
