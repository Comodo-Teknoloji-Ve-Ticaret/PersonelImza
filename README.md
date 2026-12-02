# Personel İmza

İşe giriş evraklarını SMS ile gönderilen tek linkle okutup onaylatan, yazılı şekil gereken belgeleri mobil imza veya e-imzayla imzalatan çok şirketli (SaaS) sistem.

- **Tanıtım sitesi:** önceden HTML'e çevrilmiş sayfalar (SEO), yapısal veri (JSON-LD), `sitemap.xml`, `robots.txt`, `llms.txt` (GEO), canlı demo, tasarruf hesaplayıcı, demo talep formu.
- **İK paneli:** personel, sürümlü belge şablonları (metin veya şirketin kendi PDF'i; PDF'in her sayfasına personelin adı ve T.C. kimlik no'su otomatik basılır), ıslak imzalı kâğıdın fotoğrafla yüklenmesi (fotoğraf + PDF), evrak setleri, imza süreçleri, karşı imza, ıslak imza takibi, onay tutanağı PDF, kullanıcılar, denetim kaydı, giden mesajlar.
- **Toplu işlemler ve takip:** Excel'den personel yükleme (önizlemeli), seçilen personellere tek seferde evrak gönderme, 48 saatte bitirmeyene otomatik SMS hatırlatma (en fazla 2), raporlar ve Excel'e aktarma.
- **Personel ekranı:** SMS koduyla giriş, belge belge okuma ve onay, gerekçeli "onaylamıyorum", mobil imza / e-imza, son onay, PDF indirme.
- **Platform yönetimi (Comodo):** müşteri şirketler, demo talepleri, SMS / e-posta / mobil imza entegrasyonları.

İmza sürecinin ayrıntılı tanımı: [docs/e-imza-sureci.md](docs/e-imza-sureci.md)

## Mimari

```
backend/   .NET 10, Clean Architecture
  PersonelImza.Domain          Varlıklar (19 tablo, "imza_" önekli) ve kurallar (T.C. kimlik, telefon, belge metni)
  PersonelImza.Application     Servisler, DTO'lar, imza motoru, SMS kodu, erişim kontrolü
  PersonelImza.Infrastructure  EF Core (SQL Server / SQLite), şifreleme, SMS, SMTP, e-imza doğrulama, PDF, migration'lar
  PersonelImza.Api             Minimal API uçları, JWT, rate limit, güvenlik başlıkları
  tests/PersonelImza.Tests     Gerçek API'ye karşı entegrasyon testleri
frontend/  React 19 + TypeScript + Vite + MUI
  src/marketing   Tanıtım sitesi (sunucuda HTML'e çevrilir)
  src/app         İK paneli ve platform yönetimi
  src/sign        Personel imza ekranı
  src/site        Site içeriği, SEO ve JSON-LD tek kaynaktan
docs/      e-imza süreci, SQL betiği
deploy/    IIS / Plesk yapılandırma örnekleri
```

## Güvenlik

- **Panel girişi:**
  - Erişim anahtarı (JWT) 15 dakika geçerli ve yalnız bellekte tutulur.
  - Yenileme anahtarı httpOnly + SameSite=Strict çerezde durur, her kullanımda değişir. Kullanılmış anahtar tekrar gelirse aynı zincirdeki tüm oturumlar kapanır.
- **Şifreler:**
  - PBKDF2-HMAC-SHA512, 100.000 tur.
  - 5 hatalı denemede hesap 15 dakika kilitlenir.
  - Kullanıcı yoksa da sahte doğrulama yapılır; e-posta tahmini zorlaşır.
- **İki adımlı doğrulama:** TOTP (Google / Microsoft Authenticator).
- **Anında oturum kapatma:** Her istekte hesap ve şirket hâlâ etkin mi, şifre veya rol değişmiş mi kontrol edilir. Değişmişse eski oturumlar hemen düşer.
- **Rol bazlı yetki:** Platform yöneticisi, şirket sahibi, İK uzmanı, izleyici. Şirket sahibinin işveren adına imza yetkisi ayrıca verilir.
- **Şirketler arası ayrım:**
  - Servislerde açık filtre ve EF genel sorgu filtresi olmak üzere çift katman.
  - Platform yöneticisi şirketlerin personel verisine erişemez.
- **Kişisel veriler:**
  - T.C. kimlik numarası Data Protection (AES) ile şifrelenir. Tekrar kontrolü için anahtarlı özeti (HMAC) tutulur, listelerde maskeli gösterilir.
  - Entegrasyon şifreleri de şifreli saklanır.
- **Personel linki:**
  - Link anahtarı 24 bayt rastgele; veritabanında yalnız özeti durur.
  - Giriş SMS koduyla yapılır. Kod 3 dakika geçerlidir, en çok 5 deneme hakkı vardır, 60 saniyede bir istenebilir. Süreç toplamında 10 hatalı denemede link kilitlenir.
  - SMS kodları kayıtlarda maskelenir.
- **İstek sınırları:** Giriş, SMS kodu, imza ekranı ve demo formu için ayrı rate limit. Formda bot tuzağı (honeypot) var.
- **Tarayıcı korumaları:** CSP, HSTS, X-Frame-Options DENY, nosniff, COOP. Çerezle gelen isteklerde CSRF başlığı zorunlu.
- **Delil bütünlüğü:**
  - Belge metni gönderimde dondurulur ve SHA-256 özeti alınır. İmzalanan veri sunucuda yeniden üretilir.
  - Onay ve imza kayıtları silinmez.
  - Tamamlanan dosyanın PDF'i özetiyle saklanır.

## Yerel çalıştırma

Gerekenler: .NET SDK 10, Node 22+.

```bash
# API (SQLite, demo verisi, SMS ve imza simülasyonu açık)
cd backend/src/PersonelImza.Api
ASPNETCORE_ENVIRONMENT=Development dotnet run --urls http://localhost:5080

# Ön yüz (ayrı terminal) → http://localhost:5173
cd frontend
npm install
npm run dev
```

Demo hesapları (yalnız geliştirme ortamında oluşur):

| Hesap | E-posta | Şifre |
|---|---|---|
| Şirket sahibi | `ik@ornek.test` | `Demo2026!guvenli` |
| İK uzmanı | `uzman@ornek.test` | `Demo2026!guvenli` |
| Platform yöneticisi | `admin@personelimza.test` | `Admin2026!guvenli` |

Geliştirme ortamında SMS kodları gönderilmez; personel ekranında "Demo ortamı" kutusunda görünür.

## Testler

```bash
cd backend && dotnet test   # 14 entegrasyon testi

# Tarayıcıda uçtan uca (Chrome gerekir): API boş geliştirme veritabanıyla 5080'de çalışırken
cd frontend && npm run build && npx vite preview --port 4173 &
npm run e2e
```

Uçtan uca test tanıtım sitesini, canlı demoyu, demo formunu, panelden personel ekleyip evrak göndermeyi, personelin telefondan 14 belgeyi (onay, SMS kodu, mobil imza) imzalamasını ve işverenin karşı imzasını gerçek tarayıcıda dener.

Testler şunları kapsar:

- tam imza akışı ve işveren karşı imzası, PDF üretimi
- şirketler arası veri ayrımı
- rol yetkileri
- hesap kilitleme
- SMS kodu deneme sınırı ve link kilidi
- yenileme anahtarının tekrar kullanımının tespiti
- iki adımlı doğrulama
- e-imza sahteciliği: değiştirilmiş metin, başka kişinin kimliği, nitelikli olmayan sertifika
- demo formunda onay şartı ve bot tuzağı

## Yayına alma (Plesk / IIS + SQL Server)

1. **API:**
   - Derleme: `dotnet publish backend/src/PersonelImza.Api -c Release -r win-x86 --self-contained false -o publish/api`
   - Çıktıyı sitenin `/api` alt uygulamasına yükleyin.
   - `deploy/api.web.config.ornek` dosyasını gerçek değerlerle `web.config` olarak oraya koyun. Gizli değerler yalnız sunucuda durur.
2. **Veritabanı:**
   - API açılışta migration'ları kendisi uygular (`Database:Migrate=true`).
   - Elle kurmak isterseniz `docs/sql/01-initial.sql` dosyasını çalıştırın.
   - Tüm tablolar `imza_` öneklidir; paylaşılan veritabanında diğer uygulamalarla karışmaz.
3. **Ön yüz:**
   - Derleme: `cd frontend && VITE_SITE_URL=https://alanadiniz npm run build`
   - `frontend/dist` içeriğini site köküne yükleyin.
   - `deploy/site.web.config` dosyasını `web.config` olarak oraya koyun.
4. **İlk kurulum:**
   - Platform yöneticisi `Seed__AdminEmail` ve `Seed__AdminPassword` ile oluşur; ilk girişten sonra şifreyi değiştirin.
   - Entegrasyonlar ekranından SMS sağlayıcısını tanımlayın.
   - Müşteri şirketleri "Müşteri şirketler" ekranından açın.
5. Yayın öncesi kontrol listesi için [docs/e-imza-sureci.md](docs/e-imza-sureci.md) dosyasının 7. bölümüne bakın.

GitHub Pages'e yalnız tanıtım sitesi yayınlanır (`npm run build:pages`). Panel ve imza ekranı API gerektirir.

## Açık konular

- **Marka ve alan adı:** "Personel İmza" ve `personelimza.com.tr` çalışma adıdır. Değiştirmek için `frontend/src/site/config.ts` ve `Signing:PublicBaseUrl`.
- **Fiyatlar:** `frontend/src/site/config.ts` içindeki fiyatlar örnektir; onaylanmalı.
- **Belge metinleri:** Hazır şablonlar ve KVKK metni taslaktır; hukuk onayı gerekir.
- **Mobil imza sağlayıcısı:** Sözleşme sonrası `IMobileSignatureProvider` uygulanacak (bkz. e-imza süreci, 6. bölüm).
