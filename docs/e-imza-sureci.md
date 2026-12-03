# E-imza süreci tanımı

Bu belge, Personel İmza'da bir işe giriş evrak setinin gönderilmesinden arşivlenmesine kadar izlenen süreci, imza yöntemlerini, delil kaydını ve gerçek mobil imza / e-imza sağlayıcısına geçiş adımlarını tanımlar.

> Hukuki değerlendirmeler genel çerçevedir. Hangi belgenin hangi yöntemle alınacağı müşterinin iş hukukçusu tarafından onaylanmalıdır.

## 1. İmza yöntemleri

Her belge şablonunda yöntem ayrı seçilir (`imza_document_templates.Method`).

| Yöntem | Kod | Hukuki nitelik | Kimlik doğrulama | Ne zaman |
|---|---|---|---|---|
| Okudum, onaylıyorum | `Approval` | Basit elektronik onay; delil | Oturum açılırken SMS kodu | Aydınlatma metni, yönetmelik, talimat, politika |
| SMS kodlu onay | `SmsOtp` | Basit elektronik onay; güçlü delil | Oturum kodu + belgeye özel SMS kodu | Açık rıza, gizlilik taahhüdü, önemli beyanlar |
| Mobil imza | `MobileSignature` | Güvenli elektronik imza (5070 s. K. md. 5) | Operatör + mobil imza PIN'i, sertifikadaki T.C. kimlik eşleşmesi | Yazılı şekil gereken belgeler |
| E-imza | `ESignature` | Güvenli elektronik imza | Akıllı kart/token PIN'i, NES politikası, T.C. kimlik eşleşmesi | Yazılı şekil gereken belgeler (özellikle işveren yetkilisi) |
| Islak imza | `WetSignature` | Elle atılan imza | Personel online okur; İK kâğıdı teslim aldığını işaretler | Güvenli e-imzası olmayan personelde yazılı şekil gereken belgeler |

Yazılı şekil örnekleri: süresi bir yılı aşan belirli süreli iş sözleşmesi (İş K. md. 8), rekabet yasağı (TBK md. 444), fazla çalışma onayı (Fazla Çalışma Yönetmeliği).

**İşveren karşı imzası:** Şablonda `RequiresEmployerSignature` işaretliyse, personel imzaladıktan sonra belge `AwaitingEmployer` durumuna geçer. İmza yetkisi (`imza_users.CanCountersign`) olan kullanıcı panelden belgenin yöntemiyle imzalar:

- Mobil imza ve e-imza belgeleri işveren tarafında da aynı yöntemle imzalanır.
- Onay ve SMS kodlu onay belgelerinde işveren onayını şifresini yeniden girerek verir.

## 1a. Belge kaynağı: metin veya şirketin kendi PDF'i

- **Metin belge:** Panelde yazılır veya yapıştırılır. `{{ad_soyad}}`, `{{tckn}}` gibi alanlar gönderimde doldurulur.
- **PDF belge:** Şirket kendi PDF'ini yükler (en fazla 20 MB, 300 sayfa, parolasız).
  - Gönderimde PDF'in **her sayfasının altına** 16 pt yüksekliğinde bir kimlik bandı basılır: personelin adı soyadı, T.C. kimlik numarası, görevi, işe başlama tarihi, belge kodu, sayfa no ve gönderim tarihi.
  - Bandın kapladığı en alttaki yaklaşık 0,5 cm'lik şerit boş bırakılmalıdır.
  - Bu kişiye özel PDF dondurulur (`imza_process_files`, tür `DocumentPdf`) ve SHA-256 özeti alınır.
  - Personel telefonda aynı PDF'i sayfa sayfa görür. Mobil imza ve e-imza doğrudan bu PDF'in baytları üzerine atılır.
  - Yeni PDF yüklenince yeni sürüm açılır; gönderilmiş süreçler eski sürümle kalır.

## 2. Süreç adımları ve durumlar

```mermaid
stateDiagram-v2
    [*] --> Sent: İK süreci başlatır (belgeler dondurulur, SMS gider)
    Sent --> Opened: Personel linki açar
    Opened --> InProgress: SMS koduyla giriş + ilk onay
    InProgress --> AwaitingEmployer: Personel son kodu girer, işveren imzası / ıslak imza bekleniyor
    InProgress --> Completed: Personel son kodu girer, bekleyen yok
    AwaitingEmployer --> Completed: Karşı imzalar ve ıslak imzalar tamam
    Sent --> Cancelled: İK iptal eder
    Opened --> Cancelled
    InProgress --> Cancelled
    Completed --> [*]: PDF üretilir, kopyası gönderilir
```

1. **Gönderim** (`POST /api/processes`)
   - Evrak setindeki her belgenin güncel sürümü personel bilgileriyle doldurulur.
   - Doldurulmuş metin `imza_process_documents.RenderedContent` alanına donmuş olarak yazılır, SHA-256 özeti alınır.
   - 24 baytlık rastgele bir link anahtarı üretilir. Veritabanına yalnız özeti yazılır.
   - Link şirketin belirlediği süre kadar (varsayılan 7 gün) geçerlidir.
2. **Kimlik doğrulama** (`POST /api/sign/{token}/otp`, `/verify`)
   - Kayıtlı telefona 6 haneli kod gider. Kod 3 dakika geçerlidir; aynı koda en çok 5 deneme yapılır.
   - Kodlar en az 60 saniye arayla, saatte en çok 6 kez istenebilir.
   - Sürecin toplamında 10 hatalı denemede link kilitlenir.
   - Kod doğrulanınca 30 dakikalık, kullandıkça uzayan bir oturum anahtarı verilir (`X-Sign-Session` başlığı).
3. **Belge belge onay / imza**
   - Belge sonuna kadar okunmadan onaylanamaz. Okuma süresi kaydedilir.
   - Yöntemlere göre uç noktalar:
     - `approve`: onay ve SMS kodlu onay.
     - `mobile`: mobil imza. Başlatılır, sonra durumu sorgulanır.
     - `esign`: e-imza. İmzalanacak veri indirilir, CAdES imzası yüklenir.
4. **El imzası ve son onay** (`/complete/otp`, `/complete`)
   - Personel telefon ekranına parmağıyla imzasını çizer (PNG, `imza_process_files` türü `HandSignature`).
   - İmza onay tutanağına, metin belgelerin her sayfasının altına ve şirket PDF'lerinin her sayfasının sağ altına basılır; görüntünün SHA-256 özeti her belgenin delil kaydına yazılır.
   - Çizilen imza basit elektronik imzadır; güvenli elektronik imzanın (mobil imza / e-imza) yerine geçmez.
   - Personel tüm belgeleri bitirince ikinci bir SMS koduyla bütün onaylarını kesinleştirir.
5. **İşveren tarafı**
   - Karşı imzalar atılır (`/countersign/...`).
   - Islak imzalı kâğıtlar teslim alındı olarak işaretlenir (`/wet`).
6. **Tamamlama**
   - Bütün belgeler `Completed` olunca onay tutanağı ve belgelerden tek bir PDF üretilir (`imza_process_files`) ve SHA-256 özetiyle saklanır.
   - Personele SMS ile bilgi gider; e-posta adresi kayıtlıysa PDF ekte gönderilir.

**Islak imza:** İK, personelin imzaladığı kâğıdın her sayfasının fotoğrafını panelden çeker veya galeriden seçer (en fazla 15 fotoğraf, JPEG/PNG, her biri en fazla 10 MB).
- Tarayıcı fotoğrafı düz çevirir (EXIF yönü) ve en fazla 2400 piksele küçültür.
- Fotoğraflar olduğu gibi saklanır (`WetPhoto`). Ayrıca her fotoğraf bir A4 sayfası olacak şekilde tek PDF'e dönüştürülür (`WetScanPdf`).
- İkisinin özeti delil kaydına yazılır. Islak imzalı PDF, onaylı dosyada ilgili belgenin hemen arkasına eklenir.

## 3. İmzalanan veri

Mobil imza ve e-imza şu baytları imzalar (UTF-8):

```
{Şirket unvanı}
{Belge kodu} v{sürüm} — {Belge adı}
SHA-256: {doldurulmuş metnin özeti}

{doldurulmuş metin}
```

Sunucu imzayı doğrularken veriyi veritabanındaki donmuş metinden yeniden üretir. Metin tek karakter bile değişirse imza geçersiz olur.

## 4. Delil kaydı (`imza_signature_evidences`)

Her onay ve imza için şu alanlar yazılır. Kayıtlar silinmez ve güncellenmez.

- İmzacının rolü (personel / işveren) ve adı
- Kullanılan yöntem
- Zaman (UTC)
- IP adresi ve tarayıcı bilgisi
- Belge özeti
- Beyan metni
- Belgenin sonuna kadar okunup okunmadığı ve okuma süresi
- Kullanılan SMS kodu kaydının kimliği
- Sağlayıcı adı ve işlem numarası
- CMS imza verisi
- Sertifika bilgileri: konu, seri no, yayıncı, geçerlilik sonu
- Simülasyon işareti

Ayrıca her adım `imza_audit_logs` tablosuna, her mesaj `imza_message_logs` tablosuna yazılır. Mesaj kayıtlarında doğrulama kodları maskelenir.

## 5. E-imza doğrulaması (`ESignatureService`)

1. CMS / CAdES ayrık imza çözülür. Tek imzacı olmalıdır.
2. İmza matematiği ve içerik eşleşmesi kontrol edilir (`CheckSignature`).
3. Sertifikanın geçerlilik süresine bakılır.
4. Nitelikli elektronik sertifika kontrolü yapılır: sertifika politikalarında `ESign:QualifiedPolicyOids` (varsayılan `2.16.792.1.61.0.1.5070.1.1`) aranır.
5. Sertifika konusundaki `SERIALNUMBER` (2.5.4.5) alanındaki T.C. kimlik numarası, personelin (veya işveren yetkilisinin) kayıtlı numarasıyla karşılaştırılır.
6. `ESign:TrustedRootsPath` doluysa sertifika zinciri bu klasördeki ESHS kök sertifikalarına göre doğrulanır ve çevrim içi iptal (CRL/OCSP) kontrolü yapılır.

## 6. Gerçek sağlayıcıya geçiş

Geliştirme ve demo ortamında `Signing:AllowSimulation=true`. Bu ortamda:

- SMS gönderilmez, kayda "Simülasyon" olarak düşer.
- Mobil imza 3 saniye sonra kendiliğinden "imzalandı" döner.
- E-imza geçici bir öz-imzalı sertifikayla simüle edilebilir.

Simüle imzalar delil kaydında ve PDF'te kırmızıyla "hukuki geçerliliği yok" olarak işaretlenir. **Üretimde `AllowSimulation=false` olmalıdır.**

**SMS:** Platform yöneticisi → Entegrasyonlar ekranında Netgsm veya İleti Merkezi seçilir. Kullanıcı ve şifre bilgileri ile onaylı SMS başlığı girilir. Gizli değerler Data Protection ile şifreli saklanır.

**Mobil imza:** Bir mobil imza sağlayıcısıyla (operatörlerin mobil imza hizmeti veya aracı firma) sözleşme yapılır. Ardından:

1. `IMobileSignatureProvider` uygulanır (`backend/src/PersonelImza.Infrastructure/Signing/`).
   - `StartAsync`: telefon numarası, T.C. kimlik no ve imzalanacak veriyle imza isteğini başlatır, işlem numarası döner.
   - `PollAsync`: işlemin durumunu sorgular. İmza tamamlanınca CMS imzasını döner.
2. `DependencyInjection.cs` içinde `services.AddScoped<IMobileSignatureProvider, YeniSaglayici>()` ile kaydedilir.
3. Entegrasyonlar ekranında `mobilesign.provider` alanına sağlayıcının `Name` değeri yazılır. API adresi ve anahtarlar da aynı ekrandan girilir.
4. Sağlayıcıdan dönen imza, e-imzadaki doğrulamanın aynısından geçer (5. bölüm).

**E-imza:** Personel veya yetkili kişi panelden "Belgeyi indir" ile imzalanacak dosyayı alır. Kendi e-imza yazılımıyla ayrık CAdES (.p7s) imzası oluşturup yükler. İleride tarayıcıdan doğrudan imza istenirse, sağlayıcının yerel imza aracı (localhost servisi) bu adıma bağlanır; sunucu tarafı değişmez.

## 7. Yayın öncesi kontrol listesi

- [ ] Belge metinleri iş hukukçusu tarafından onaylandı; her belgenin yöntemi belirlendi.
- [ ] `Signing:AllowSimulation=false`, `Signing:ExposeOtp=false`.
- [ ] `Jwt:Key` (en az 48 karakter) ve `Security:PiiKey` (en az 32 karakter) sunucuda, repoda değil. `PiiKey` sonradan **değiştirilmemeli**; değişirse T.C. kimlik tekrar kontrolü bozulur.
- [ ] SMS sağlayıcısı ve onaylı başlık tanımlandı.
- [ ] Mobil imza sağlayıcısı sözleşmesi ve entegrasyonu tamam (yoksa ilgili belgeler ıslak imzaya alınır).
- [ ] `ESign:TrustedRootsPath` ESHS kök sertifikalarıyla dolduruldu.
- [ ] Şirket sahipleri ve İK kullanıcıları için iki adımlı doğrulama açıldı.
- [ ] KVKK aydınlatma metni ve veri işleme sözleşmesi (müşteri: veri sorumlusu, Personel İmza: veri işleyen) hazır.
