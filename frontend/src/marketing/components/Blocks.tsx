import { Accordion, AccordionDetails, AccordionSummary, Box, Button, Card, CardContent, Chip, Container, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import CheckIcon from '@mui/icons-material/Check'
import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { brand, plans, pricingNote, type Faq } from '../../site/config'
import { colors } from '../../theme'

export function Section({ id, eyebrow, title, intro, children, tone = 'white' }: {
  id?: string; eyebrow?: string; title: string; intro?: ReactNode; children: ReactNode; tone?: 'white' | 'ground' | 'ink'
}) {
  const bg = tone === 'ground' ? colors.ground : tone === 'ink' ? colors.ink : '#fff'
  const fg = tone === 'ink' ? '#fff' : undefined
  return (
    <Box component="section" id={id} sx={{ bgcolor: bg, color: fg, py: { xs: 7, md: 10 } }} aria-labelledby={id ? `${id}-baslik` : undefined}>
      <Container maxWidth="lg">
        <Stack spacing={1.5} sx={{ mb: 5, maxWidth: 720 }}>
          {eyebrow && <Typography variant="overline" sx={{ color: tone === 'ink' ? '#8FE0C8' : colors.seal }}>{eyebrow}</Typography>}
          <Typography variant="h2" id={id ? `${id}-baslik` : undefined} sx={{ fontSize: { xs: 28, md: 38 }, textWrap: 'balance' }}>{title}</Typography>
          {intro && <Typography sx={{ fontSize: 17, color: tone === 'ink' ? 'rgba(255,255,255,0.8)' : 'text.secondary', maxWidth: 640 }}>{intro}</Typography>}
        </Stack>
        {children}
      </Container>
    </Box>
  )
}

export function PageHero({ eyebrow, title, intro, children }: { eyebrow: string; title: string; intro: ReactNode; children?: ReactNode }) {
  return (
    <Box sx={{ bgcolor: colors.ground, borderBottom: `1px solid ${colors.line}` }}>
      <Container maxWidth="lg" sx={{ py: { xs: 6, md: 9 } }}>
        <Typography variant="overline" sx={{ color: colors.seal }}>{eyebrow}</Typography>
        <Typography variant="h1" sx={{ fontSize: { xs: 32, md: 46 }, mt: 1, maxWidth: 820, textWrap: 'balance' }}>{title}</Typography>
        <Typography sx={{ fontSize: 18, color: 'text.secondary', mt: 2, maxWidth: 680 }}>{intro}</Typography>
        {children}
      </Container>
    </Box>
  )
}

export function CtaBand({ title = 'İlk personelinizin evraklarını bugün online imzalatın', text }: { title?: string; text?: string }) {
  return (
    <Box component="section" sx={{ bgcolor: colors.ink, color: '#fff', py: { xs: 7, md: 9 } }}>
      <Container maxWidth="md" sx={{ textAlign: 'center' }}>
        <Typography variant="h2" sx={{ fontSize: { xs: 26, md: 34 }, textWrap: 'balance' }}>{title}</Typography>
        <Typography sx={{ mt: 2, color: 'rgba(255,255,255,0.8)', fontSize: 17 }}>
          {text ?? `${brand.trialDays} gün ücretsiz, kredi kartı gerekmez. Hazır belgelerle aynı gün başlarsınız.`}
        </Typography>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} justifyContent="center" sx={{ mt: 4 }}>
          <Button component={Link} to="/demo" size="large" variant="contained" color="secondary">Ücretsiz deneyin</Button>
          <Button component={Link} to="/e-imza" size="large" variant="outlined" sx={{ color: '#fff', borderColor: 'rgba(255,255,255,0.5)' }}>Süreç nasıl işler?</Button>
        </Stack>
      </Container>
    </Box>
  )
}

export function FaqList({ items }: { items: Faq[] }) {
  return (
    <Box>
      {items.map((f, i) => (
        <Accordion key={f.q} disableGutters elevation={0} defaultExpanded={i === 0}
          sx={{ borderBottom: `1px solid ${colors.line}`, bgcolor: 'transparent', '&:before': { display: 'none' } }}>
          <AccordionSummary expandIcon={<ExpandMoreIcon />} sx={{ px: 0 }}>
            <Typography component="h3" sx={{ fontWeight: 600, fontSize: 17 }}>{f.q}</Typography>
          </AccordionSummary>
          <AccordionDetails sx={{ px: 0, pt: 0 }}>
            <Typography sx={{ color: 'text.secondary', maxWidth: 760, lineHeight: 1.7 }}>{f.a}</Typography>
          </AccordionDetails>
        </Accordion>
      ))}
    </Box>
  )
}

export function PlanCards() {
  return (
    <Stack spacing={2}>
      <Box sx={{ display: 'grid', gap: 2.5, gridTemplateColumns: { xs: '1fr', md: 'repeat(3, 1fr)' }, alignItems: 'stretch' }}>
        {plans.map((p) => (
          <Card key={p.id} sx={{ position: 'relative', borderColor: p.highlight ? colors.seal : colors.line, borderWidth: p.highlight ? 2 : 1, display: 'flex', flexDirection: 'column' }}>
            <CardContent sx={{ p: 3, display: 'flex', flexDirection: 'column', gap: 2, flex: 1 }}>
              <Stack direction="row" justifyContent="space-between" alignItems="center">
                <Typography variant="h5" component="h3">{p.name}</Typography>
                {p.highlight && <Chip label="Önerilen" size="small" sx={{ bgcolor: colors.sealSoft, color: colors.seal }} />}
              </Stack>
              <Typography variant="body2" color="text.secondary" sx={{ minHeight: 40 }}>{p.audience}</Typography>
              <Box>
                {p.price === null
                  ? <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: 32 }}>Teklif</Typography>
                  : <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: 36, fontVariantNumeric: 'tabular-nums' }}>
                      ₺{p.price.toLocaleString('tr-TR')}<Typography component="span" color="text.secondary" sx={{ fontSize: 15, fontWeight: 500 }}> / {p.period} + KDV</Typography>
                    </Typography>}
              </Box>
              <Stack spacing={1} sx={{ flex: 1 }}>
                {p.features.map((f) => (
                  <Stack key={f} direction="row" spacing={1} alignItems="flex-start">
                    <CheckIcon fontSize="small" sx={{ color: colors.seal, mt: '2px' }} />
                    <Typography variant="body2">{f}</Typography>
                  </Stack>
                ))}
              </Stack>
              <Button component={Link} to={`/demo?paket=${p.id}`} variant={p.highlight ? 'contained' : 'outlined'} color={p.highlight ? 'secondary' : 'primary'} size="large">{p.cta}</Button>
            </CardContent>
          </Card>
        ))}
      </Box>
      <Typography variant="body2" color="text.secondary">{pricingNote}</Typography>
    </Stack>
  )
}

/** Belge → yöntem tablosu: ürünün hukuki mantığını tek bakışta gösterir. */
export function MethodTable() {
  const rows: [string, string, string, 'legal' | 'seal' | 'plain'][] = [
    ['İş sözleşmesi (1 yılı aşan belirli süreli)', 'Mobil imza / e-imza / ıslak', 'İş Kanunu md. 8 — yazılı şekil', 'legal'],
    ['Rekabet yasağı sözleşmesi', 'Mobil imza / e-imza / ıslak', 'TBK md. 444 — yazılı şekil', 'legal'],
    ['Fazla çalışma onayı', 'Mobil imza / e-imza / ıslak', 'Fazla Çalışma Yönetmeliği — yazılı onay', 'legal'],
    ['KVKK açık rıza, gizlilik taahhüdü', 'Belgeye özel SMS koduyla onay', 'İspat için güçlü delil', 'seal'],
    ['KVKK aydınlatma, İSG talimatı, iç yönetmelik', 'SMS doğrulamalı "okudum, onaylıyorum"', 'Tebliğ ve bilgilendirme', 'plain'],
  ]
  const tone = { legal: [colors.legalSoft, colors.legal], seal: [colors.sealSoft, colors.seal], plain: [colors.ground, colors.inkSoft] }
  return (
    <TableContainer component={Card}>
      <Table>
        <TableHead>
          <TableRow><TableCell>Belge</TableCell><TableCell>Önerilen yöntem</TableCell><TableCell>Dayanak</TableCell></TableRow>
        </TableHead>
        <TableBody>
          {rows.map(([doc, method, basis, t]) => (
            <TableRow key={doc}>
              <TableCell sx={{ fontWeight: 500 }}>{doc}</TableCell>
              <TableCell><Chip size="small" label={method} sx={{ bgcolor: tone[t][0], color: tone[t][1] }} /></TableCell>
              <TableCell sx={{ color: 'text.secondary' }}>{basis}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', px: 2, py: 1.5 }}>
        Örnek sınıflandırmadır. Her belgenin yöntemini panelde siz seçersiniz; iş hukukçunuzla teyit etmenizi öneririz.
      </Typography>
    </TableContainer>
  )
}
