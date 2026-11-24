# Comodo Personel İmza — 30 Sayfalık Dijital İşe Giriş Evrakları & Tek Link Onay Sistemi

İşverenlerin yeni işe aldıkları personele 30 sayfalık işe giriş özlük dosyasını (Belirsiz Süreli İş Sözleşmesi, İSG Talimatnamesi, KVKK Açık Rıza, Gizlilik/NDA, Zimmet ve İç Yönetmelik) kağıt ve toner harcamadan **tek bir linkle** gönderip her sayfa için **"Okudum, anladım, onaylıyorum"** onayı ve **dijital ıslak imza** almasını sağlayan sistem.

## Öne Çıkan Özellikler

1. **İşveren Yönetim Paneli (`#panel`)**
   - Yeni personel bilgilerini (Ad Soyad, T.C. Kimlik No, Telefon, Görev, Departman, Maaş, İşe Başlama Tarihi) girerek 30 sayfanın tamamını otomatik doldurma
   - Tek kullanımlık personel imza linkini kopyalama veya **WhatsApp ile tek tıkla işçiye gönderme**
   - İşçinin 30 sayfanın kaçıncı sayfasında olduğunu (`12/30 Sayfa Okundu`, `30/30 İmzalandı`) canlı takip etme
   - Kurtarılan kağıt sayısı, baskı/toner maliyeti (`₺`) ve kazanılan İK zamanı (`Dakika`) istatistikleri
2. **Personel (İşçi) Tek Link 30 Sayfa Okuma & İmza Ekranı (`#imza/<token>`)**
   - 1'den 30'a kadar tüm resmi işe giriş evrak sayfalarını sırayla okuma ve her sayfa için **"Okudum, anladım, onaylıyorum"** kutucuğu ile zaman damgalı onay
   - Kalan sayfalar için hızlı toplu onay seçeneği
   - Dokunmatik ekran (parmakla) veya fare ile **Canlı Islak İmza Çizim Pedi (`HTML5 Canvas`)** ve **Otomatik Kaligrafik İmza** seçeneği
3. **30 Sayfalık İmzalı Özlük Dosyası & PDF Çıktısı**
   - Tüm 30 sayfanın altında personelin ıslak imzası, `"Okudum, Anladım, Onaylıyorum"` beyanı, zaman damgası ve doğrulama kodu (`TR-IMZA-...`) basılı olarak tek tıkla A4 PDF yazdırma / kaydetme
4. **Mimari**
   - **Backend:** `.NET 10 Clean Architecture` (`Domain`, `Application`, `Infrastructure`, `WebApi`)
   - **Frontend:** `React 19 + TypeScript + Vite`
