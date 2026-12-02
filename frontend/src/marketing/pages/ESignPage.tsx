import { Box, Card, CardContent, Chip, Stack, Typography } from '@mui/material'
import { CtaBand, MethodTable, PageHero, Section } from '../components/Blocks'
import { colors } from '../../theme'

const methods: { name: string; weight: string; how: string; when: string; tone: 'legal' | 'seal' | 'plain' }[] = [
  { name: 'Mobil imza', weight: 'Güvenli elektronik imza', tone: 'legal', how: 'Personel "Mobil imza ile imzala"ya basar, operatörü telefonuna onay mesajı gönderir, personel mobil imza şifresini girer.', when: 'İş sözleşmesi, rekabet yasağı, fazla çalışma onayı' },
  { name: 'E-imza', weight: 'Güvenli elektronik imza', tone: 'legal', how: 'Akıllı kart veya USB token ile bilgisayardan imzalanır. Sistem imzayı, sertifikanın nitelikli olduğunu ve T.C. kimlik eşleşmesini doğrular.', when: 'Mobil imza yerine; genelde işveren yetkilisi için' },
  { name: 'SMS kodlu onay', weight: 'Güçlü elektronik delil', tone: 'seal', how: 'Belgeye özel tek kullanımlık kod telefona gelir; personel kodu girerek o belgeyi onaylar.', when: 'Açık rıza, gizlilik taahhüdü, önemli beyanlar' },
  { name: 'Okudum, onaylıyorum', weight: 'Elektronik delil', tone: 'plain', how: 'Personel SMS koduyla girdiği oturumda belgeyi sonuna kadar okur ve onay kutusunu işaretler.', when: 'Aydınlatma metni, yönetmelik, talimat, politika' },
  { name: 'Islak imza', weight: 'Elle atılan imza', tone: 'legal', how: 'Personel metni online okur, kâğıt nüshayı imzalar; İK imzalı kâğıdı teslim aldığını sisteme not düşer.', when: 'Personelin güvenli e-imzası yoksa yazılı şekil gereken belgeler' },
]

const flow = [
  ['Gönderim', 'İK personeli ekler ve evrak setini seçer. Belgeler personelin bilgileriyle doldurulur ve o anki halleriyle dondurulur. Personele SMS ile kişiye özel link gider (varsayılan 7 gün geçerli).'],
  ['Kimlik doğrulama', 'Personel linki açar, kayıtlı telefonuna gelen 6 haneli kodu girer. Kod 3 dakika geçerlidir; 5 hatalı denemede geçersiz olur.'],
  ['Belge belge onay', 'Her belge, yöntemine göre onaylanır veya imzalanır. Sonuna kadar okunmayan belge onaylanamaz. Her adım delil kaydına yazılır.'],
  ['Son onay', 'Tüm belgeler bitince personel ikinci bir SMS koduyla bütün onaylarını kesinleştirir.'],
  ['İşveren karşı imzası', 'İki taraflı belgeler "işveren imzası bekliyor" durumuna geçer. Yetkili kişi panelden mobil imza veya e-imzayla imzalar.'],
  ['Arşiv', 'Süreç tamamlanınca onay tutanağı ve tüm belgeler tek PDF olur, SHA-256 özetiyle saklanır, personele kopyası gönderilir.'],
]

export function ESignPage() {
  const tone = { legal: [colors.legalSoft, colors.legal], seal: [colors.sealSoft, colors.seal], plain: [colors.ground, colors.inkSoft] }
  return (
    <>
      <PageHero eyebrow="E-imza süreci" title="Hangi belge nasıl imzalanır, süreç nasıl işler?"
        intro="5070 sayılı Elektronik İmza Kanunu'na göre güvenli elektronik imza elle atılan imzayla aynı hukuki sonucu doğurur. Sistem her belgeyi gereken yöntemle imzalatır; geri kalanını SMS doğrulamalı onayla hızlandırır." />

      <Section id="yontemler" eyebrow="Yöntemler" title="Beş imza ve onay yöntemi">
        <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
          {methods.map((m) => (
            <Card key={m.name}>
              <CardContent sx={{ p: 3 }}>
                <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between">
                  <Typography variant="h6" component="h3">{m.name}</Typography>
                  <Chip size="small" label={m.weight} sx={{ bgcolor: tone[m.tone][0], color: tone[m.tone][1] }} />
                </Stack>
                <Typography color="text.secondary" sx={{ mt: 1.2, lineHeight: 1.65 }}>{m.how}</Typography>
                <Typography variant="body2" sx={{ mt: 1.5 }}><b>Ne zaman:</b> {m.when}</Typography>
              </CardContent>
            </Card>
          ))}
        </Box>
      </Section>

      <Section id="akis" eyebrow="Adım adım" title="İmza süreci baştan sona" tone="ground">
        <Box component="ol" sx={{ m: 0, p: 0, listStyle: 'none', display: 'grid', gap: 1.5 }}>
          {flow.map(([t, d], i) => (
            <Box component="li" key={t} sx={{ display: 'grid', gridTemplateColumns: '48px 1fr', gap: 2, bgcolor: '#fff', border: `1px solid ${colors.line}`, borderRadius: 2, p: 2.5 }}>
              <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: 26, color: colors.seal }}>{i + 1}</Typography>
              <Box>
                <Typography variant="h6" component="h3">{t}</Typography>
                <Typography color="text.secondary" sx={{ mt: 0.5, lineHeight: 1.65 }}>{d}</Typography>
              </Box>
            </Box>
          ))}
        </Box>
      </Section>

      <Section id="belge-yontem" eyebrow="Örnek sınıflandırma" title="Hangi belgeye hangi yöntem?">
        <MethodTable />
      </Section>

      <Section id="saglayici" eyebrow="Altyapı" title="Mobil imza sağlayıcısı" tone="ground"
        intro="Mobil imza, GSM operatörlerinin mobil imza hizmeti veya aracı sağlayıcılar üzerinden alınır. Personel İmza sağlayıcıdan bağımsızdır: sözleşme yaptığınız sağlayıcı sisteme tanımlanır, imzalar aynı doğrulamadan geçer.">
        <Typography color="text.secondary" sx={{ maxWidth: 720, lineHeight: 1.7 }}>
          E-imzada personel veya yetkili kişi imzalanacak belgeyi kendi akıllı kart / token yazılımıyla imzalar; ortaya çıkan CAdES imza dosyası sisteme yüklenir.
          Sistem imzanın belgeyle birebir eşleştiğini, sertifikanın geçerlilik süresini, nitelikli elektronik sertifika olduğunu ve sertifikadaki T.C. kimlik numarasının
          imzacıyla aynı olduğunu kontrol eder. İsteğe bağlı olarak sertifika zinciri ve iptal durumu da denetlenir.
        </Typography>
      </Section>
      <CtaBand title="Süreci kendi belgelerinizle deneyin" />
    </>
  )
}
