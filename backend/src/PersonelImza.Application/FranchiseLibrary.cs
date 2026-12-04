using System.Reflection;
using PersonelImza.Domain;

namespace PersonelImza.Application;

/// <summary>
/// Kurye franchise sözleşme seti (müşterinin Word dosyasından aktarıldı). Metinler Library/KuryeFranchise/*.txt dosyalarındadır;
/// [[Etiket]] alanlarını personel imza sırasında doldurur, imzası her sayfanın altına basılır.
/// </summary>
public static class FranchiseLibrary
{
    public const string PackageName = "Kurye franchise sözleşme seti";

    private static readonly (string Code, string Title, string Category, bool Employer)[] Items =
    [
        ("FRS-01", "Paket Taşıma / Dağıtım / Teslimat Hizmeti Franchise Sözleşmesi", "Sözleşme", true),
        ("FRS-02", "Franchise Sözleşmesine Ek Fikri ve Sınai Haklara İlişkin Sözleşme", "Sözleşme", true),
        ("FRS-03", "Franchise Sözleşmesine Ek Hizmet Sözleşmesi", "Sözleşme", true),
        ("FRS-04", "Franchise Sözleşmesine Ek Kişisel Verilerin Korunması Hakkında Sözleşme", "Sözleşme", true),
        ("FRS-05", "Franchise Sözleşmesine Ek Gizlilik Hakkında Sözleşme", "Sözleşme", true),
        ("FRS-06", "Kalite Standartları Taahhütnamesi", "Taahhütname", false),
        ("FRS-07", "Çalışma Prensipleri ve Disiplin Süreci Talimatı", "Talimat", false),
        ("FRS-08", "Hizmet Verenlerin Kişisel Verilerinin İşlenmesine İlişkin Aydınlatma Metni", "KVKK", false),
        ("FRS-09", "Hizmet Veren Açık Rıza Metni", "KVKK", false),
        ("FRS-10", "Motosiklet Kullanma Güvenlik Talimatı", "Talimat", false),
        ("FRS-11", "Ek B Tipi Taşıt Kiralama Sözleşmesi", "Sözleşme", true),
        ("FRS-12", "EK-1 B Tipi Taşıt Kiralama Sözleşmesi Ödeme Detayları", "Sözleşme", true),
        ("FRS-13", "EK-3 Firma Çalışanı Taşıt Sürücüsüne İlişkin Bilgiler", "Sözleşme", true),
        ("FRS-14", "Kişisel Koruyucu Malzeme Teslim Tutanağı", "Tutanak", false),
    ];

    public static IReadOnlyList<LibraryTemplate> All { get; } = Items.Select(i => new LibraryTemplate(i.Code, i.Title, i.Category, SignatureMethod.Approval, i.Employer,
        "Şirketin kendi sözleşme metnidir; personel boş alanları doldurur, okuyup onaylar ve sonunda imzasını çizer.", Read(i.Code))).ToList();

    private static string Read(string code)
    {
        var asm = typeof(FranchiseLibrary).Assembly;
        var name = asm.GetManifestResourceNames().Single(n => n.EndsWith($".KuryeFranchise.{code}.txt", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name)!;
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }
}
