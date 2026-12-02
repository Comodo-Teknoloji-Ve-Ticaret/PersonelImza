import { Box, Card, CardContent, Typography } from '@mui/material'
import { CtaBand, PageHero, Section } from '../components/Blocks'
import { colors } from '../../theme'

const groups: { title: string; items: [string, string][] }[] = [
  {
    title: 'Belgeler',
    items: [
      ['14 hazır işe giriş belgesi', 'İş sözleşmesi, KVKK metinleri, İSG talimatları, zimmet, gizlilik, rekabet yasağı, fazla çalışma onayı ve daha fazlası. Örnek metindir; hukukçunuzla gözden geçirin.'],
      ['Otomatik doldurma', 'Ad soyad, maskeli T.C. kimlik no, görev, departman, işe başlama tarihi, şirket unvanı ve adresi belgeye kendiliğinden yazılır.'],
      ['Sürüm takibi', 'Metni değiştirdiğinizde yeni sürüm açılır. Personelin onayladığı sürüm hiçbir zaman değişmez.'],
      ['Evrak setleri', 'Beyaz yaka, mavi yaka, stajyer gibi farklı setler oluşturun; personele uygun seti tek tıkla gönderin.'],
    ],
  },
  {
    title: 'İmza ve onay',
    items: [
      ['Beş yöntem, belge bazında', '"Okudum, onaylıyorum", belgeye özel SMS kodu, mobil imza, e-imza ve ıslak imza. Her belgenin yöntemini siz seçersiniz.'],
      ['SMS ile kimlik doğrulama', 'Link tek başına yetmez. Kayıtlı telefona gelen tek kullanımlık kodla giriş yapılır.'],
      ['Mobil imza ve e-imza', 'İmza doğrulanır, sertifikanın nitelikli olup olmadığı ve T.C. kimlik numarasının personelle eşleştiği kontrol edilir.'],
      ['İşveren karşı imzası', 'İş sözleşmesi gibi iki taraflı belgelerde yetkili kişi panelden kendi imzasıyla karşı imzayı atar.'],
    ],
  },
  {
    title: 'Takip ve arşiv',
    items: [
      ['Canlı takip', 'Hangi personel linki açtı, kaç belge kaldı, kim işveren imzası bekliyor; tek ekranda.'],
      ['Yeni link ve hatırlatma', 'Süresi dolan ya da kilitlenen link için tek tıkla yeni link gönderin; eski link geçersizleşir.'],
      ['Onay tutanağı PDF', 'Tüm belgeler, delil satırları ve tutanak tek PDF\'te. Personele e-postayla kopyası gider.'],
      ['Denetim kaydı', 'Giriş, belge değişikliği, gönderim ve onayların tamamı kim, ne zaman, hangi IP bilgisiyle kayıtlı.'],
    ],
  },
  {
    title: 'Güvenlik',
    items: [
      ['Şifreli kişisel veri', 'T.C. kimlik numaraları veritabanında AES ile ayrıca şifrelenir; listelerde maskeli görünür.'],
      ['İki adımlı doğrulama', 'Panel girişinde Google / Microsoft Authenticator kodu.'],
      ['Şirketler birbirinden ayrık', 'Her şirket yalnız kendi verisini görür. Platform yöneticileri bile personel verisine erişemez.'],
      ['Saldırıya karşı sınırlar', 'Hatalı şifre ve kod denemelerinde kilitleme, istek sınırları, güvenlik başlıkları.'],
    ],
  },
]

export function FeaturesPage() {
  return (
    <>
      <PageHero eyebrow="Özellikler" title="İşe giriş evrakının baştan sona dijital hali"
        intro="Belgeyi hazırlamaktan arşivlemeye kadar her adım tek yerde. Personel için uygulama yok, İK için kâğıt yok." />
      {groups.map((g, i) => (
        <Section key={g.title} title={g.title} tone={i % 2 ? 'ground' : 'white'}>
          <Box sx={{ display: 'grid', gap: 2.5, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
            {g.items.map(([t, d]) => (
              <Card key={t}>
                <CardContent sx={{ p: 3 }}>
                  <Typography variant="h6" component="h3" sx={{ color: colors.ink }}>{t}</Typography>
                  <Typography color="text.secondary" sx={{ mt: 1, lineHeight: 1.65 }}>{d}</Typography>
                </CardContent>
              </Card>
            ))}
          </Box>
        </Section>
      ))}
      <CtaBand />
    </>
  )
}
