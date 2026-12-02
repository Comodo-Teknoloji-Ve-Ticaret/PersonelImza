import { Box, Button, Card, CardContent, Chip, Container, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material'
import LockIcon from '@mui/icons-material/LockOutlined'
import VerifiedIcon from '@mui/icons-material/VerifiedOutlined'
import SmsIcon from '@mui/icons-material/SmsOutlined'
import { Link } from 'react-router-dom'
import { brand, faqs } from '../../site/config'
import { colors } from '../../theme'
import { CtaBand, FaqList, MethodTable, PlanCards, Section } from '../components/Blocks'
import { LiveDemo } from '../components/LiveDemo'
import { RoiCalculator } from '../components/RoiCalculator'

const steps = [
  ['Personeli ekleyin', 'Ad, telefon ve T.C. kimlik no yeterli. Evrak setini seçin; belgeler personelin bilgileriyle otomatik dolar.'],
  ['Link SMS ile gider', 'Personel linke dokunur, telefonuna gelen tek kullanımlık kodla kimliğini doğrular.'],
  ['Personel okur ve onaylar', 'Her belge sonuna kadar okunmadan onaylanamaz. Yazılı şekil gereken belgeler mobil imza veya e-imzayla imzalanır.'],
  ['Karşı imza ve arşiv', 'Gereken belgelerde işveren yetkilisi panelden imzalar. Onay tutanağı PDF üretilir, personele kopyası gider.'],
]

const evidence = [
  ['Belgenin dondurulmuş metni', 'Gönderim anındaki tam metin ve SHA-256 özeti'],
  ['Kimlik doğrulama', 'Kayıtlı telefona gelen kodla, saniyesi saniyesine'],
  ['Okuma kanıtı', 'Belge sonuna kadar kaydırıldı mı, ne kadar süre okundu'],
  ['Cihaz ve ağ', 'IP adresi ve tarayıcı bilgisi'],
  ['Güvenli e-imza', 'Mobil imza / e-imza verisi, sertifika ve T.C. kimlik eşleşmesi'],
  ['Değişmez kayıt', 'Onaylar silinemez ve düzenlenemez; her işlem denetim kaydında'],
]

export function HomePage() {
  return (
    <>
      <Box component="section" sx={{ background: `linear-gradient(180deg, ${colors.ground} 0%, #fff 100%)`, borderBottom: `1px solid ${colors.line}` }}>
        <Container maxWidth="lg" sx={{ py: { xs: 6, md: 10 }, display: 'grid', gap: { xs: 6, md: 8 }, gridTemplateColumns: { xs: '1fr', md: '1.15fr 1fr' }, alignItems: 'center' }}>
          <Stack spacing={3}>
            <Chip label="Kâğıt, toner ve dosya dolabı yok" sx={{ alignSelf: 'flex-start', bgcolor: colors.sealSoft, color: colors.seal }} />
            <Typography variant="h1" sx={{ fontSize: { xs: 36, md: 54 }, lineHeight: 1.08, textWrap: 'balance' }}>
              İşe giriş evraklarını tek linkle imzalatın
            </Typography>
            <Typography sx={{ fontSize: { xs: 17, md: 19 }, color: 'text.secondary', maxWidth: 560 }}>
              Yeni personele SMS ile link gönderin. Personel 30 sayfalık evrakı telefonundan okur, her belgeyi onaylar; iş sözleşmesi gibi
              belgeleri mobil imza veya e-imzayla imzalar. Siz panelden kim, neyi, ne zaman onayladı görürsünüz.
            </Typography>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
              <Button component={Link} to="/demo" size="large" variant="contained" color="secondary">{brand.trialDays} gün ücretsiz deneyin</Button>
              <Button href="#canli-demo" size="large" variant="outlined">Personel ekranını deneyin</Button>
            </Stack>
            <Stack direction="row" spacing={3} useFlexGap flexWrap="wrap" sx={{ color: 'text.secondary', pt: 1 }}>
              <Trust icon={<VerifiedIcon fontSize="small" />} text="5070 s. Kanun: mobil imza ve e-imza" />
              <Trust icon={<SmsIcon fontSize="small" />} text="SMS ile kimlik doğrulama" />
              <Trust icon={<LockIcon fontSize="small" />} text="Kişisel veriler şifreli" />
            </Stack>
          </Stack>
          <Box id="canli-demo" sx={{ scrollMarginTop: 90 }}>
            <LiveDemo />
            <Typography variant="caption" color="text.secondary" sx={{ display: 'block', textAlign: 'center', mt: 1.5 }}>
              Personelin telefonunda gördüğü ekran. Deneyin: kod 482913
            </Typography>
          </Box>
        </Container>
      </Box>

      <Section id="kagit-mi-link-mi" eyebrow="Kâğıt mı, link mi?" title="Aynı evrak, çok daha az iş" intro="Islak imzalı dosyanın her adımı İK'nın zamanını alır. Linkle aynı işi personel kendi telefonunda yapar.">
        <Card>
          <Box sx={{ overflowX: 'auto' }}>
            <Table>
              <TableHead><TableRow><TableCell /><TableCell>Kâğıtla</TableCell><TableCell sx={{ color: `${colors.seal} !important` }}>{brand.name} ile</TableCell></TableRow></TableHead>
              <TableBody>
                {[
                  ['Personelin gelmesi', 'İlk gün ofiste imza masası', 'İşe başlamadan önce, telefondan'],
                  ['Eksik imza', 'Sayfa sayfa elle kontrol', 'Onaylanmadan tamamlanamaz'],
                  ['Belge güncelleme', 'Eski çıktılar dolapta kalır', 'Sürüm takibi otomatik'],
                  ['İspat', 'Kim, ne zaman imzaladı belirsiz', 'Zaman, IP, doğrulanan telefon, belge özeti'],
                  ['Arşiv', 'Klasör, dolap, tarama', 'Tek PDF, saniyede bulunur'],
                ].map(([k, a, b]) => (
                  <TableRow key={k}><TableCell sx={{ fontWeight: 600 }}>{k}</TableCell><TableCell sx={{ color: 'text.secondary' }}>{a}</TableCell><TableCell>{b}</TableCell></TableRow>
                ))}
              </TableBody>
            </Table>
          </Box>
        </Card>
      </Section>

      <Section id="nasil-calisir" eyebrow="Nasıl çalışır" title="Dört adımda kâğıtsız işe giriş" tone="ground">
        <Box component="ol" sx={{ listStyle: 'none', p: 0, m: 0, display: 'grid', gap: 2.5, gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', md: 'repeat(4, 1fr)' } }}>
          {steps.map(([t, d], i) => (
            <Card component="li" key={t}>
              <CardContent sx={{ p: 3 }}>
                <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: 30, color: colors.seal }}>{i + 1}</Typography>
                <Typography variant="h6" component="h3" sx={{ mt: 1 }}>{t}</Typography>
                <Typography variant="body2" color="text.secondary" sx={{ mt: 1, lineHeight: 1.65 }}>{d}</Typography>
              </CardContent>
            </Card>
          ))}
        </Box>
      </Section>

      <Section id="hangi-belge" eyebrow="Hukuki çerçeve" title="Her belge kendi yöntemiyle imzalanır"
        intro="Online onay her belge için yeterli değildir. Kanunun yazılı şekil aradığı belgeler güvenli elektronik imza ister; sistem bunu belge bazında ayırır.">
        <MethodTable />
        <Button component={Link} to="/e-imza" sx={{ mt: 2 }}>E-imza süreci nasıl işler?</Button>
      </Section>

      <Section id="delil" eyebrow="İspat" title="Her onay, gösterebileceğiniz bir delille saklanır" tone="ink"
        intro="Bir anlaşmazlıkta 'bu belgeyi görmedim' itirazına karşı elinizde ne olduğu bellidir.">
        <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', md: 'repeat(3, 1fr)' } }}>
          {evidence.map(([t, d]) => (
            <Box key={t} sx={{ border: '1px solid rgba(255,255,255,0.16)', borderRadius: 2, p: 2.5 }}>
              <Typography sx={{ fontWeight: 600 }}>{t}</Typography>
              <Typography variant="body2" sx={{ color: 'rgba(255,255,255,0.75)', mt: 0.5 }}>{d}</Typography>
            </Box>
          ))}
        </Box>
      </Section>

      <Section id="tasarruf" eyebrow="Hesaplayın" title="Yılda ne kadar kâğıt ve zaman kazanırsınız?">
        <RoiCalculator />
      </Section>

      <Section id="fiyatlar" eyebrow="Fiyatlar" title="Personel sayınıza göre seçin" tone="ground"
        intro={`${brand.trialDays} gün ücretsiz deneyin. Kredi kartı istenmez, taahhüt yoktur.`}>
        <PlanCards />
      </Section>

      <Section id="sss" eyebrow="Sık sorulanlar" title="İK yöneticilerinin ilk sordukları">
        <FaqList items={faqs.slice(0, 5)} />
        <Button component={Link} to="/sss" sx={{ mt: 2 }}>Tüm sorular</Button>
      </Section>

      <CtaBand />
    </>
  )
}

function Trust({ icon, text }: { icon: React.ReactNode; text: string }) {
  return <Stack direction="row" spacing={0.8} alignItems="center">{icon}<Typography variant="body2">{text}</Typography></Stack>
}
