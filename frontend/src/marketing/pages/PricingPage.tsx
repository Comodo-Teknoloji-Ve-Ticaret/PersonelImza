import { Table, TableBody, TableCell, TableHead, TableRow, Card, Box } from '@mui/material'
import { faqs } from '../../site/config'
import { CtaBand, FaqList, PageHero, PlanCards, Section } from '../components/Blocks'

const compare: [string, string, string, string][] = [
  ['Aylık personel süreci', '20', '100', 'Sınırsız'],
  ['SMS gönderimleri', 'Dahil', 'Dahil', 'Dahil, kendi başlığınızla'],
  ['Hazır belge kütüphanesi', '✓', '✓', '✓'],
  ['Mobil imza / e-imza doğrulama', '✓', '✓', '✓'],
  ['İşveren karşı imzası', '—', '✓', '✓'],
  ['Panel kullanıcısı', '2', '10', 'Sınırsız'],
  ['Denetim kaydı', '✓', '✓', '✓'],
  ['Entegrasyon (bordro, İK yazılımı)', '—', '—', '✓'],
]

export function PricingPage() {
  return (
    <>
      <PageHero eyebrow="Fiyatlar" title="Kâğıt ve toner bütçesinden daha az"
        intro="Tek fiyat, gizli ücret yok. SMS gönderimleri pakete dahil. Ücretsiz denemede tüm özellikler açık." />
      <Section title="Paketler"><PlanCards /></Section>
      <Section title="Paket karşılaştırması" tone="ground">
        <Card>
          <Box sx={{ overflowX: 'auto' }}>
            <Table>
              <TableHead><TableRow><TableCell /><TableCell>Başlangıç</TableCell><TableCell>İşletme</TableCell><TableCell>Kurumsal</TableCell></TableRow></TableHead>
              <TableBody>{compare.map((r) => <TableRow key={r[0]}>{r.map((c, i) => <TableCell key={i} sx={i === 0 ? { fontWeight: 600 } : undefined}>{c}</TableCell>)}</TableRow>)}</TableBody>
            </Table>
          </Box>
        </Card>
      </Section>
      <Section title="Fiyatlarla ilgili sorular">
        <FaqList items={faqs.filter((f) => /deneme|kurulum|mobil imzası yoksa/i.test(f.q))} />
      </Section>
      <CtaBand />
    </>
  )
}
