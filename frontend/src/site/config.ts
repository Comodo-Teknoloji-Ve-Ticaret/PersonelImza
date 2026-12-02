/**
 * Tanıtım sitesinin tek içerik kaynağı: marka, fiyat, SSS, rehber yazıları ve her sayfanın SEO bilgisi.
 * Sayfalar, önceden üretilen HTML (prerender), JSON-LD, sitemap.xml ve llms.txt buradan beslenir.
 * Fiyatlar ve iletişim bilgileri yayından önce Comodo tarafından onaylanmalıdır.
 */

export const SITE_URL = (import.meta.env.VITE_SITE_URL ?? 'https://personelimza.com.tr').replace(/\/$/, '')

export const brand = {
  name: 'Personel İmza',
  legalName: 'Comodo Teknoloji ve Ticaret',
  tagline: 'İşe giriş evrakları tek linkle, kâğıtsız.',
  description:
    'Yeni personelin işe giriş evraklarını SMS ile gönderilen tek linkle okutun ve onaylatın. İş sözleşmesi gibi yazılı şekil gereken belgeler mobil imza veya e-imzayla, diğerleri SMS doğrulamalı onayla. Her adım delil olarak kaydedilir.',
  email: 'merhaba@personelimza.com.tr',
  phone: '+90 242 000 00 00',
  city: 'Antalya',
  trialDays: 14,
}

export const nav = [
  { to: '/ozellikler', label: 'Özellikler' },
  { to: '/e-imza', label: 'E-imza süreci' },
  { to: '/fiyatlar', label: 'Fiyatlar' },
  { to: '/rehber', label: 'Rehber' },
  { to: '/sss', label: 'SSS' },
]

export interface Plan {
  id: string
  name: string
  price: number | null
  period: string
  audience: string
  features: string[]
  highlight?: boolean
  cta: string
}

export const plans: Plan[] = [
  {
    id: 'baslangic',
    name: 'Başlangıç',
    price: 990,
    period: 'ay',
    audience: 'Yılda birkaç kez işe alım yapan küçük işletmeler',
    features: ['Ayda 20 personel süreci', 'SMS gönderimleri dahil', '14 hazır işe giriş belgesi', 'Onay tutanağı PDF', '2 panel kullanıcısı'],
    cta: 'Ücretsiz deneyin',
  },
  {
    id: 'isletme',
    name: 'İşletme',
    price: 2490,
    period: 'ay',
    audience: 'Düzenli işe alım yapan, birden fazla İK çalışanı olan şirketler',
    features: ['Ayda 100 personel süreci', 'SMS gönderimleri dahil', 'İşveren karşı imzası', 'Sınırsız belge ve evrak seti', '10 panel kullanıcısı', 'İki adımlı doğrulama zorunluluğu'],
    highlight: true,
    cta: 'Ücretsiz deneyin',
  },
  {
    id: 'kurumsal',
    name: 'Kurumsal',
    price: null,
    period: '',
    audience: 'Çok şubeli yapılar ve yüksek hacimli işe alım',
    features: ['Sınırsız süreç', 'Kendi SMS başlığınız', 'Mobil imza sağlayıcı entegrasyonu', 'Bordro / İK yazılımı entegrasyonu', 'Öncelikli destek'],
    cta: 'Teklif isteyin',
  },
]

export const pricingNote =
  'Fiyatlara KDV dahil değildir. Mobil imza ve e-imza sertifikası personele aittir; sertifika ücretini personel veya işveren operatöre / sertifika sağlayıcısına öder.'

export interface Faq {
  q: string
  a: string
}

export const faqs: Faq[] = [
  {
    q: 'Online onaylanan işe giriş evrakları hukuken geçerli mi?',
    a: '5070 sayılı Elektronik İmza Kanunu\'na göre güvenli elektronik imza (mobil imza ve e-imza) elle atılan imzayla aynı hukuki sonucu doğurur. "Okudum, onaylıyorum" ve SMS kodlu onay ise basit elektronik onaydır; kimin, hangi belgeyi, ne zaman, hangi telefonla doğrulayarak onayladığını gösteren elektronik delil niteliğindedir. Kanunun yazılı şekil aradığı belgeler için sistem mobil imza, e-imza veya ıslak imza kullanmanızı sağlar. Belgelerinizin hangi yöntemle alınacağını iş hukukçunuzla belirlemenizi öneririz.',
  },
  {
    q: 'Hangi belgeler mutlaka ıslak imza veya e-imza ister?',
    a: 'Örnek olarak rekabet yasağı sözleşmesi (TBK md. 444), fazla çalışma onayı (Fazla Çalışma Yönetmeliği) ve süresi bir yılı aşan belirli süreli iş sözleşmesi (İş Kanunu md. 8) yazılı şekle tabidir. Bu belgelerde mobil imza veya e-imza kullanılabilir; personelin güvenli elektronik imzası yoksa o belge için ıslak imza seçeneği vardır. KVKK aydınlatma metni, iç yönetmelik, İSG talimatları gibi belgeler SMS doğrulamalı onayla alınabilir.',
  },
  {
    q: 'Personelin bir uygulama indirmesi gerekiyor mu?',
    a: 'Hayır. Personele SMS ile kişiye özel bir link gider. Link telefonun tarayıcısında açılır; personel telefonuna gelen kodu girer ve belgeleri sırayla okuyup onaylar.',
  },
  {
    q: 'Personelin mobil imzası yoksa ne olur?',
    a: 'Mobil imza GSM operatörlerinden alınır. Personelin mobil imzası yoksa ilgili belgeyi ıslak imzalı olarak tanımlayabilirsiniz: personel metni online okur, kâğıt nüshayı imzalar, İK teslim aldığını sisteme işler. Diğer tüm belgeler yine online tamamlanır.',
  },
  {
    q: 'Onay sırasında hangi bilgiler delil olarak saklanıyor?',
    a: 'Her belge için: belgenin gönderim anındaki tam metni ve SHA-256 özeti, onay zamanı, personelin IP adresi ve cihaz bilgisi, SMS ile doğrulanan telefon, belgeyi sonuna kadar okuduğu ve okuma süresi. Mobil imza ve e-imzada ayrıca imza verisi ve sertifika bilgisi saklanır. Süreç bitince tüm bunlar tek bir onay tutanağı PDF\'inde toplanır.',
  },
  {
    q: 'Link başka birinin eline geçerse ne olur?',
    a: 'Link tek başına yetmez. Belgeleri açmak için personelin kayıtlı cep telefonuna gelen tek kullanımlık kod gerekir. Kod 3 dakika geçerlidir, 5 hatalı denemede geçersiz olur, çok sayıda hatalı denemede link kilitlenir. İK tek tıkla yeni link üretebilir; eski link hemen geçersizleşir.',
  },
  {
    q: 'Belge metnini değiştirirsem eski onaylar ne olur?',
    a: 'Her belge sürümlüdür. Metni değiştirdiğinizde yeni sürüm açılır; daha önce gönderilmiş ve onaylanmış belgeler, personelin gördüğü sürümle aynen saklanır.',
  },
  {
    q: 'Kişisel veriler nasıl korunuyor?',
    a: 'T.C. kimlik numarası gibi kişisel veriler veritabanında ayrıca şifrelenir. Bağlantılar HTTPS ile şifrelidir, panel girişinde iki adımlı doğrulama kullanılabilir, her işlem kayıt altına alınır. Platform yöneticileri müşteri şirketlerin personel verisine erişemez; veri sorumlusu işveren, Personel İmza veri işleyendir.',
  },
  {
    q: 'Kurulum ne kadar sürer?',
    a: 'Aynı gün başlayabilirsiniz. Hesabınızla birlikte 14 hazır işe giriş belgesi ve bir standart evrak seti gelir. Kendi metinlerinizi yapıştırıp ad soyad, T.C. kimlik no, görev, işe başlama tarihi gibi alanları otomatik doldurabilirsiniz.',
  },
  {
    q: 'Ücretsiz deneme var mı?',
    a: `Evet, ${brand.trialDays} gün ücretsiz deneyebilirsiniz. Deneme için kredi kartı istenmez; demo talep formunu doldurmanız yeterli.`,
  },
]

export interface Guide {
  slug: string
  title: string
  description: string
  updated: string
  sections: { h: string; p: string[] }[]
}

export const guides: Guide[] = [
  {
    slug: 'ise-giris-evraklari-listesi',
    title: 'İşe giriş evrakları listesi: işveren neleri imzalatmalı?',
    description: 'Yeni personelden istenen belgeler ve işe girişte imzalatılan evraklar; hangisinin online onayla, hangisinin güvenli elektronik imzayla alınabileceği.',
    updated: '2026-12-02',
    sections: [
      {
        h: 'Kısa cevap',
        p: [
          'İşe girişte personelden iki tür evrak toplanır: personelin getirdiği belgeler (kimlik, diploma, sağlık raporu, banka bilgisi gibi) ve işverenin personele imzalattığı belgeler (iş sözleşmesi, KVKK aydınlatma metni, iç yönetmelik, İSG talimatları gibi). İkinci grup online alınabilir; kanunun yazılı şekil aradığı belgeler için mobil imza veya e-imza kullanılmalıdır.',
        ],
      },
      {
        h: 'Personele imzalatılan belgeler',
        p: [
          'İş sözleşmesi: süresi bir yılı aşan belirli süreli sözleşmeler yazılı şekle tabidir (İş Kanunu md. 8). Belirsiz süreli sözleşmede de yazılı yapılması ispat açısından önerilir.',
          'KVKK çalışan aydınlatma metni ve gerekiyorsa açık rıza beyanı. Açık rıza işe alım şartı yapılamaz.',
          'İş sağlığı ve güvenliği talimatları ve eğitim tebliğ tutanağı (6331 sayılı Kanun).',
          'Personel yönetmeliği, disiplin esasları, bilgi güvenliği ve davranış kuralları gibi iç düzenlemeler.',
          'Zimmet tutanağı, gizlilik taahhütnamesi, gerekiyorsa rekabet yasağı sözleşmesi (TBK md. 444, yazılı şekil) ve fazla çalışma onayı (yazılı onay, her yıl yenilenir).',
        ],
      },
      {
        h: 'Hangisi hangi yöntemle alınmalı?',
        p: [
          'Yazılı şekil şartı olan belgeler: mobil imza, e-imza veya ıslak imza. 5070 sayılı Kanun md. 5 uyarınca güvenli elektronik imza elle atılan imzayla aynı hukuki sonucu doğurur.',
          'Bilgilendirme ve iç düzenleme belgeleri: SMS ile kimliği doğrulanmış personelden "okudum, onaylıyorum" onayı. Onay zamanı, IP, cihaz ve belge özeti delil olarak saklanır.',
          'Sınırda kalan belgeler için iş hukukçunuzun görüşünü alın. Personel İmza\'da her belgenin yöntemini ayrı ayrı seçebilirsiniz.',
        ],
      },
    ],
  },
  {
    slug: 'e-imza-ile-is-sozlesmesi',
    title: 'E-imza veya mobil imza ile iş sözleşmesi geçerli mi?',
    description: 'Güvenli elektronik imzayla imzalanan iş sözleşmesinin hukuki durumu, mobil imza ile e-imza farkı ve işverenin karşı imzası.',
    updated: '2026-12-02',
    sections: [
      {
        h: 'Kısa cevap',
        p: [
          'Evet. 5070 sayılı Elektronik İmza Kanunu md. 5\'e göre güvenli elektronik imza, elle atılan imza ile aynı hukuki sonucu doğurur. Mobil imza ve nitelikli sertifikalı e-imza güvenli elektronik imzadır. Bu nedenle yazılı şekil gereken iş sözleşmesi güvenli elektronik imzayla imzalanabilir.',
        ],
      },
      {
        h: 'Mobil imza ile e-imza farkı',
        p: [
          'E-imza, akıllı kart veya USB token içindeki nitelikli sertifikayla bilgisayardan atılır; kart okuyucu ve imza yazılımı gerekir.',
          'Mobil imza, GSM operatöründen alınan ve SIM karta yüklenen nitelikli sertifikayla telefondan atılır. Personel ekrandaki onay mesajını telefonunda onaylar; kart okuyucu gerekmez.',
        ],
      },
      {
        h: 'İşveren de imzalamalı',
        p: [
          'İş sözleşmesi iki taraflıdır. Personel imzaladıktan sonra işveren adına yetkili kişinin de imzası gerekir. Personel İmza\'da bu belgeler "işveren imzası bekliyor" durumuna geçer; yetkili kişi panelden kendi mobil imzası veya e-imzasıyla karşı imzayı atar.',
        ],
      },
    ],
  },
  {
    slug: 'mobil-imza-nedir',
    title: 'Mobil imza nedir, personel nasıl alır?',
    description: 'Mobil imzanın ne olduğu, nereden ve nasıl alındığı, işe giriş evraklarında nasıl kullanıldığı.',
    updated: '2026-12-02',
    sections: [
      {
        h: 'Kısa cevap',
        p: [
          'Mobil imza, cep telefonunun SIM kartına yüklenen nitelikli elektronik sertifikayla atılan güvenli elektronik imzadır. GSM operatörlerinin mağazalarından kimlikle başvurularak alınır ve yıllık ücretlidir.',
        ],
      },
      {
        h: 'İşe giriş evraklarında kullanımı',
        p: [
          'Personel imza ekranında "Mobil imza ile imzala" düğmesine basar. Operatörü telefonuna bir onay mesajı gönderir; personel mesajı onaylayıp mobil imza şifresini girer. İmza birkaç saniye içinde sisteme düşer, sertifikadaki T.C. kimlik numarası personelin kaydıyla karşılaştırılır.',
          'Personelin mobil imzası yoksa ilgili belge için ıslak imza seçeneği kullanılabilir; diğer belgeler online tamamlanır.',
        ],
      },
    ],
  },
]

export interface SeoEntry {
  path: string
  title: string
  description: string
  changefreq?: 'weekly' | 'monthly' | 'yearly'
  priority?: number
}

export const seoPages: SeoEntry[] = [
  { path: '/', title: 'İşe giriş evraklarını online imzalatın | Personel İmza', description: 'Yeni personelin işe giriş evraklarını SMS ile gelen tek linkle okutun ve onaylatın. Mobil imza, e-imza ve SMS doğrulamalı onay. Kâğıt yok, her adım delil olarak kayıtlı.', priority: 1, changefreq: 'weekly' },
  { path: '/ozellikler', title: 'Özellikler | Personel İmza', description: 'Hazır işe giriş belgeleri, otomatik doldurma, SMS doğrulama, mobil imza, e-imza, işveren karşı imzası, onay tutanağı PDF ve denetim kaydı.', priority: 0.9, changefreq: 'monthly' },
  { path: '/e-imza', title: 'E-imza ve mobil imza süreci nasıl işler? | Personel İmza', description: 'İşe giriş evraklarında hangi belgenin onayla, hangisinin mobil imza veya e-imzayla alınacağı ve imza sürecinin adım adım işleyişi.', priority: 0.9, changefreq: 'monthly' },
  { path: '/fiyatlar', title: 'Fiyatlar | Personel İmza', description: 'Personel İmza paketleri ve fiyatları. 14 gün ücretsiz deneme, kredi kartı gerekmez.', priority: 0.8, changefreq: 'monthly' },
  { path: '/sss', title: 'Sıkça sorulan sorular | Personel İmza', description: 'Online onayın hukuki geçerliliği, mobil imza, KVKK, delil kaydı ve kurulum hakkında sık sorulan sorular.', priority: 0.8, changefreq: 'monthly' },
  { path: '/rehber', title: 'İK rehberi: işe giriş evrakları ve e-imza | Personel İmza', description: 'İşe giriş evrakları, e-imza ile iş sözleşmesi ve mobil imza hakkında İK yöneticileri için kısa rehberler.', priority: 0.7, changefreq: 'monthly' },
  { path: '/demo', title: 'Ücretsiz deneme ve demo talebi | Personel İmza', description: 'Personel İmza\'yı 14 gün ücretsiz deneyin. Formu doldurun, aynı gün hesabınızı açalım.', priority: 0.8, changefreq: 'yearly' },
  { path: '/kvkk', title: 'KVKK aydınlatma metni | Personel İmza', description: 'Personel İmza internet sitesi ve demo talep formu için kişisel verilerin işlenmesine ilişkin aydınlatma metni.', priority: 0.3, changefreq: 'yearly' },
  ...guides.map((g) => ({ path: `/rehber/${g.slug}`, title: `${g.title} | Personel İmza`, description: g.description, priority: 0.7, changefreq: 'monthly' as const })),
]

export function seoFor(path: string): SeoEntry | undefined {
  const clean = path.replace(/\/+$/, '') || '/'
  return seoPages.find((p) => p.path === clean)
}
