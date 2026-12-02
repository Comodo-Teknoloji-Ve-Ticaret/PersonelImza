import { Container, Typography } from '@mui/material'
import { brand } from '../../site/config'

const parts: [string, string][] = [
  ['Veri sorumlusu', `${brand.legalName} ("${brand.name}"), bu internet sitesi ve demo talep formu aracılığıyla elde edilen kişisel veriler bakımından veri sorumlusudur.`],
  ['İşlenen veriler', 'Demo talep formunda paylaştığınız ad soyad, şirket adı, telefon, e-posta, çalışan sayısı ve mesajınız; ayrıca güvenlik amacıyla IP adresiniz ve talep zamanı.'],
  ['Amaç ve hukuki sebep', 'Talebinize dönüş yapmak, deneme hesabı açmak ve ürün hakkında bilgi vermek (KVKK md. 5/2-c, sözleşmenin kurulması); kötüye kullanımı önlemek (md. 5/2-f, meşru menfaat).'],
  ['Aktarım', 'Verileriniz pazarlama amacıyla üçüncü kişilere aktarılmaz. Barındırma ve e-posta hizmeti aldığımız tedarikçilerle yalnız hizmetin gerektirdiği ölçüde paylaşılabilir.'],
  ['Saklama süresi', 'Talep verileri, talep sonuçlandıktan sonra en fazla 2 yıl saklanır ve ardından silinir veya anonim hale getirilir.'],
  ['Haklarınız', `KVKK md. 11 kapsamındaki haklarınız için ${brand.email} adresine yazabilirsiniz. Başvurular en geç 30 gün içinde yanıtlanır.`],
  ['Panel ve personel verileri', 'Müşterilerimizin panele yüklediği personel verileri bakımından veri sorumlusu ilgili işverendir; Personel İmza bu verileri işveren adına ve onun talimatıyla işleyen veri işleyendir.'],
]

export function KvkkPage() {
  return (
    <Container maxWidth="md" sx={{ py: { xs: 5, md: 8 } }}>
      <Typography variant="h1" sx={{ fontSize: { xs: 30, md: 40 } }}>KVKK aydınlatma metni</Typography>
      <Typography color="text.secondary" sx={{ mt: 1 }}>Taslak metindir; yayından önce hukuk danışmanınızca onaylanmalıdır.</Typography>
      {parts.map(([h, p]) => (
        <section key={h}>
          <Typography variant="h2" sx={{ fontSize: 22, mt: 4 }}>{h}</Typography>
          <Typography sx={{ mt: 1, lineHeight: 1.75 }}>{p}</Typography>
        </section>
      ))}
    </Container>
  )
}
