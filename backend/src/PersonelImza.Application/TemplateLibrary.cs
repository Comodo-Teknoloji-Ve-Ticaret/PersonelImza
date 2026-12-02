using PersonelImza.Domain;

namespace PersonelImza.Application;

public record LibraryTemplate(string Code, string Title, string Category, SignatureMethod Method, bool RequiresEmployerSignature, string? LegalNote, string Content);

/// <summary>
/// Yeni şirkete kurulan örnek işe giriş evrakları. Metinler başlangıç taslağıdır; şirketin iş hukukçusu tarafından
/// gözden geçirilmeden kullanılmamalıdır (panelde de bu uyarı gösterilir).
/// </summary>
public static class TemplateLibrary
{
    public const string Disclaimer = "Örnek metindir. Kullanmadan önce iş hukukçunuza kontrol ettirin.";

    public static readonly IReadOnlyList<LibraryTemplate> All =
    [
        new("IGE-01", "Belirsiz Süreli İş Sözleşmesi", "Sözleşme", SignatureMethod.MobileSignature, true,
            "Yazılı şekil önerilir (4857 s. İş K. md. 8). Güvenli elektronik imza veya ıslak imza kullanın.", """
## Madde 1 – Taraflar
Bu sözleşme, {{sirket_unvani}} ("İşveren") ile T.C. kimlik numarası {{tckn}} olan {{ad_soyad}} ("İşçi") arasında, aşağıdaki şartlarla belirsiz süreli olarak düzenlenmiştir.

## Madde 2 – İşin konusu ve yeri
İşçi, {{departman}} biriminde {{pozisyon}} olarak işe alınmıştır. Çalışma yeri {{sirket_adresi}} adresidir; işçi, işverenin aynı il sınırları içindeki diğer birimlerinde de görevlendirilebilir.
---sayfa---
## Madde 3 – İşe başlama ve deneme süresi
İşe başlama tarihi {{ise_baslama}} olarak belirlenmiştir. İlk iki ay deneme süresidir; bu süre içinde taraflar sözleşmeyi bildirim süresine gerek olmaksızın ve tazminatsız feshedebilir.

## Madde 4 – Çalışma süresi
Haftalık çalışma süresi 45 saattir. Günlük çalışma saatleri, ara dinlenmeleri ve vardiya düzeni işyeri personel yönetmeliğinde belirtilir.
---sayfa---
## Madde 5 – Ücret
İşçinin aylık brüt ücreti işe giriş bildiriminde belirtilen tutardır ve her ayın son iş günü işçinin maaş hesabına yatırılır.

## Madde 6 – Yıllık izin ve tatiller
İşçi, 4857 sayılı İş Kanunu ve işyeri izin esaslarına göre yıllık ücretli izin, hafta tatili ve resmi tatil haklarından yararlanır.
---sayfa---
## Madde 7 – Fesih
Sözleşmenin feshinde 4857 sayılı İş Kanunu'nun bildirim süreleri ile kıdem ve ihbar tazminatına ilişkin hükümleri uygulanır.

## Madde 8 – Diğer hükümler
Bu sözleşmede hüküm bulunmayan hallerde 4857 sayılı İş Kanunu ve ilgili mevzuat uygulanır. Uyuşmazlıklarda işyerinin bulunduğu yer iş mahkemeleri yetkilidir. Sözleşme {{bugun}} tarihinde elektronik ortamda düzenlenmiştir.
"""),
        new("IGE-02", "KVKK Çalışan Aydınlatma Metni", "KVKK", SignatureMethod.Approval, false, null, """
## Veri sorumlusu
6698 sayılı Kişisel Verilerin Korunması Kanunu uyarınca kişisel verileriniz, veri sorumlusu sıfatıyla {{sirket_unvani}} tarafından işlenmektedir.

## İşlenen veriler
Kimlik, iletişim, özlük, banka hesap, eğitim, sağlık raporu ve adli sicil bilgileriniz ile işyeri giriş-çıkış kayıtlarınız işlenir.
---sayfa---
## İşleme amaçları
Verileriniz iş sözleşmesinin kurulması ve ifası, bordro ve SGK işlemleri, iş sağlığı ve güvenliği yükümlülükleri ile yasal bildirimlerin yapılması amacıyla işlenir.

## Aktarım
Verileriniz kanuni yükümlülükler kapsamında SGK, vergi dairesi ve yetkili kamu kurumlarıyla; maaş ödemesi için anlaşmalı bankayla paylaşılır.
---sayfa---
## Toplama yöntemi ve hukuki sebep
Verileriniz sözleşmenin ifası, hukuki yükümlülük ve meşru menfaat hukuki sebeplerine dayanarak elektronik ve fiziki ortamda toplanır.

## Haklarınız
KVKK md. 11 kapsamındaki taleplerinizi İnsan Kaynakları birimine yazılı olarak iletebilirsiniz. Başvurular en geç 30 gün içinde yanıtlanır.
"""),
        new("IGE-03", "KVKK Açık Rıza Beyanı", "KVKK", SignatureMethod.SmsOtp, false,
            "Açık rıza işe alım şartı yapılamaz; personel reddetse de iş ilişkisi etkilenmez.", """
## Beyan
Aydınlatma metnini okudum. Fotoğrafımın şirket içi duyurularda ve personel kartında kullanılmasına açık rıza veriyorum.

## Geri alma
Bu rızamı dilediğim zaman İK birimine bildirerek geri alabileceğimi biliyorum. Rızanın geri alınması iş ilişkimi etkilemez.
"""),
        new("IGE-04", "Gizlilik ve Sır Saklama Taahhütnamesi", "Taahhütname", SignatureMethod.SmsOtp, false, null, """
## Kapsam
{{ad_soyad}}, görevi sırasında öğrendiği müşteri listeleri, fiyat politikaları, tedarikçi bilgileri ve her türlü ticari sırrı gizli tutmayı kabul eder.

## Süre
Gizlilik yükümlülüğü, iş sözleşmesi süresince ve sözleşmenin herhangi bir nedenle sona ermesinden sonra da devam eder.
---sayfa---
## Belgelerin iadesi
İşçi, iş ilişkisi sona erdiğinde şirkete ait tüm belge, dosya ve dijital verileri iade eder ve kopyasını saklamaz.

## İhlal
Bu taahhüdün ihlali haklı nedenle fesih sebebidir. İşverenin uğradığı zararın tazminini talep etme hakkı saklıdır.
"""),
        new("IGE-05", "Fazla Çalışma Onay Formu", "Onay", SignatureMethod.MobileSignature, false,
            "Fazla Çalışma Yönetmeliği yazılı onay ister; her yıl yenilenir.", """
## Onay
Fazla Çalışma ve Fazla Sürelerle Çalışma Yönetmeliği uyarınca, ihtiyaç halinde yıllık 270 saati geçmemek üzere fazla çalışma yapmayı kabul ediyorum.

## Geçerlilik
Bu onay {{bugun}} tarihinden itibaren bir yıl için geçerlidir. Onayımı 30 gün önceden yazılı bildirimde bulunarak geri alabileceğimi biliyorum.
"""),
        new("IGE-06", "İş Sağlığı ve Güvenliği Talimatları", "İSG", SignatureMethod.Approval, false, null, """
## Genel kurallar
İşçi, 6331 sayılı İş Sağlığı ve Güvenliği Kanunu kapsamında verilen talimatlara uymak ve kendisinin ve çalışma arkadaşlarının sağlığını tehlikeye atmamakla yükümlüdür.

## Kişisel koruyucu donanım
Çalışma alanında gerekli koruyucu donanımların kullanımı zorunludur. Hasarlı donanım derhal birim amirine bildirilir.
---sayfa---
## Makine ve ekipman güvenliği
Yetkisi ve eğitimi olmayan personel makine ve ekipmanları çalıştıramaz. Bakım sırasında kilitleme ve etiketleme kurallarına uyulur.

## Acil durum
Yangın ve deprem anında en yakın acil çıkıştan çıkılır, asansör kullanılmaz ve toplanma alanında yoklama beklenir.
---sayfa---
## İş kazası bildirimi
Her iş kazası ve ramak kala olay, aynı gün içinde birim amirine ve iş güvenliği uzmanına bildirilir.

## Hijyen
Çalışma alanının temiz ve düzenli tutulmasına özen gösterilir; hijyen talimatlarına uyulur.
---sayfa---
## Eğitim
İşçiye işe başlarken temel iş sağlığı ve güvenliği eğitimi verilir. Eğitim kayıtları özlük dosyasında saklanır.

## Tebliğ
İşçi, yukarıdaki talimatların kendisine tebliğ edildiğini ve anladığını beyan eder.
"""),
        new("IGE-07", "Personel Yönetmeliği ve Disiplin Esasları", "Yönetmelik", SignatureMethod.Approval, false, null, """
## Çalışma saatleri
Mesai 08.30'da başlar, 18.00'de sona erer. 12.30–13.30 arası öğle dinlenmesidir.

## Giriş-çıkış
Personel giriş ve çıkışlarını kartlı geçiş sistemiyle kaydeder. Başkası adına kart okutmak yasaktır.
---sayfa---
## Devamsızlık
İşe gelemeyecek personel mesai başlamadan önce birim amirine bilgi verir. Mazeretsiz devamsızlık disiplin işlemine konu olur.

## Sağlık raporu
Sağlık raporları en geç ertesi iş günü İK birimine iletilir.
---sayfa---
## Görev değişikliği
İşçinin görev yeri ve vardiyası, iş sözleşmesi hükümleri çerçevesinde değiştirilebilir.

## Disiplin cezaları
Kurallara aykırı davranışlarda sözlü uyarı, yazılı ihtar ve iş sözleşmesinin feshi sırasıyla uygulanabilir.
---sayfa---
## Savunma hakkı
Disiplin işlemi öncesinde işçinin yazılı savunması alınır.

## Yürürlük
Bu yönetmelik işyeri ilan panosunda ve personel portalında yayımlandığı tarihte yürürlüğe girer.
"""),
        new("IGE-08", "Zimmet Tutanağı", "Tutanak", SignatureMethod.Approval, false, null, """
## Teslim edilenler
Personel kartı, dolap anahtarı ve görev için gerekli iş kıyafetleri {{ad_soyad}} adlı personele teslim edilmiştir.

## Kullanım ve iade
İşçi, zimmetli malzemeleri özenle kullanmayı ve iş ilişkisi sona erdiğinde eksiksiz iade etmeyi kabul eder.
"""),
        new("IGE-09", "Bilgi Güvenliği Politikası", "Politika", SignatureMethod.Approval, false, null, """
## Kullanım amacı
Şirket bilgisayarı, e-posta ve internet kaynakları yalnızca iş amaçlı kullanılır.

## Şifreler
Şifreler kişiseldir, kimseyle paylaşılmaz ve en az 90 günde bir değiştirilir.
---sayfa---
## Veri aktarımı
Şirket verileri kişisel USB bellek, bulut hesabı veya mesajlaşma uygulamalarına aktarılmaz.

## Şüpheli içerik
Şüpheli e-posta ve bağlantılar açılmadan bilgi işlem birimine bildirilir.
"""),
        new("IGE-10", "Kıyafet ve Davranış Kuralları", "Politika", SignatureMethod.Approval, false, null, """
## Kıyafet
Personel işyerinde temiz ve işin gerektirdiği kıyafetle bulunur.

## Davranış
Müşteri, tedarikçi ve çalışma arkadaşlarına karşı saygılı ve nazik davranılır.
---sayfa---
## Sigara
İşyerinde sigara yalnızca belirlenmiş alanlarda içilir.

## Sosyal medya
Şirket adına sosyal medyada açıklama yapılmaz ve şirket içi görüntüler paylaşılmaz.
"""),
        new("IGE-11", "Taciz ve Ayrımcılığı Önleme Politikası", "Politika", SignatureMethod.Approval, false, null, """
## İlke
Şirket psikolojik taciz, cinsel taciz ve her türlü ayrımcılığa karşı sıfır tolerans politikası uygular.

## Bildirim
Taciz veya ayrımcılığa uğrayan ya da tanık olan personel, durumu İK birimine gizlilik içinde bildirebilir.
---sayfa---
## Koruma
Bildirimde bulunan personel hiçbir şekilde olumsuz muameleye maruz bırakılmaz.

## İnceleme
Şikâyetler en geç 15 gün içinde incelenir ve sonuç ilgiliye bildirilir.
"""),
        new("IGE-12", "Yıllık İzin Kullanım Esasları", "Politika", SignatureMethod.Approval, false, null, """
## Hak kazanma
Yıllık izin hakkı, deneme süresi dahil bir yıllık kıdemden sonra kazanılır.

## Süreler
İzin süresi 1–5 yıl kıdemde 14 gün, 5–15 yıl kıdemde 20 gün, 15 yıl ve üzeri kıdemde 26 gündür.
---sayfa---
## Talep
İzin talepleri en az 15 gün önceden İK birimine yapılır.

## Bölünme
Yıllık izin işverenle anlaşılarak bölümler halinde kullanılabilir; bölümlerden biri 10 günden az olamaz.
"""),
        new("IGE-13", "Maaş ve Bordro Bilgilendirmesi", "Bilgilendirme", SignatureMethod.Approval, false, null, """
## Ödeme
Ücretler, işverenin anlaştığı bankada açılan maaş hesabına yatırılır. Hesap açılışı için gerekli belgeler İK tarafından bankaya iletilir.

## Bordro
Bordrolar her ay e-posta ile gönderilir. Bordroya itiraz, tebliğden itibaren 30 gün içinde İK birimine yapılır.
"""),
        new("IGE-14", "Rekabet Yasağı Sözleşmesi", "Sözleşme", SignatureMethod.MobileSignature, true,
            "TBK md. 444 yazılı şekil arar. Güvenli elektronik imza veya ıslak imza kullanın.", """
## Yasak
{{ad_soyad}}, iş sözleşmesinin sona ermesinden itibaren 1 yıl süreyle aynı ilde işverenle rekabet eden bir işletmede aynı görevde çalışmamayı kabul eder.

## Sınır
Bu yasak TBK md. 444–447 hükümlerine tabidir ve işçinin ekonomik geleceğini hakkaniyete aykırı şekilde tehlikeye düşüremez.
"""),
    ];
}
