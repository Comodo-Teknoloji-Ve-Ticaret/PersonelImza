import { Box, Card, CardContent, Slider, Stack, Typography } from '@mui/material'
import { useState } from 'react'
import { colors } from '../../theme'

/** Kâğıt ve İK zamanı tasarruf tahmini. Varsayımlar ekranda açıkça yazılı. */
export function RoiCalculator() {
  const [hires, setHires] = useState(60)
  const [pages, setPages] = useState(30)
  const [minutes, setMinutes] = useState(40)
  const pageCost = 1.5 // baskı + toner + kâğıt, sayfa başı ₺ (iki nüsha için 2 ile çarpılır)
  const hourCost = 400 // İK saat maliyeti ₺

  const sheets = hires * pages * 2
  const printCost = sheets * pageCost
  const hours = Math.round((hires * minutes) / 60)
  const timeCost = hours * hourCost

  const fmt = (n: number) => n.toLocaleString('tr-TR', { maximumFractionDigits: 0 })
  return (
    <Box sx={{ display: 'grid', gap: 3, gridTemplateColumns: { xs: '1fr', md: '1.1fr 1fr' }, alignItems: 'start' }}>
      <Card>
        <CardContent sx={{ p: 3 }}>
          <Stack spacing={3}>
            <Field label="Yılda işe alınan personel" value={hires} min={5} max={500} step={5} onChange={setHires} unit="kişi" />
            <Field label="İşe giriş evrakı" value={pages} min={5} max={80} step={1} onChange={setPages} unit="sayfa" />
            <Field label="Kişi başı imzalatma, kontrol ve dosyalama" value={minutes} min={10} max={120} step={5} onChange={setMinutes} unit="dk" />
          </Stack>
        </CardContent>
      </Card>
      <Card sx={{ bgcolor: colors.ink, color: '#fff', borderColor: colors.ink }}>
        <CardContent sx={{ p: 3 }}>
          <Typography variant="overline" sx={{ color: '#8FE0C8' }}>Yıllık tahmini tasarruf</Typography>
          <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: 44, fontVariantNumeric: 'tabular-nums', mt: 1 }}>₺{fmt(printCost + timeCost)}</Typography>
          <Stack spacing={1.2} sx={{ mt: 2 }}>
            <Row k="Basılmayan sayfa (2 nüsha)" v={`${fmt(sheets)} sayfa`} />
            <Row k="Baskı, toner, kâğıt" v={`₺${fmt(printCost)}`} />
            <Row k="İK'ya kalan zaman" v={`${fmt(hours)} saat`} />
            <Row k="Zamanın karşılığı" v={`₺${fmt(timeCost)}`} />
          </Stack>
          <Typography variant="caption" sx={{ display: 'block', mt: 2, color: 'rgba(255,255,255,0.65)' }}>
            Varsayım: sayfa başı ₺{pageCost} baskı maliyeti, İK saat maliyeti ₺{hourCost}. Arşiv dolabı, kargo ve kayıp evrak maliyeti dahil değildir.
          </Typography>
        </CardContent>
      </Card>
    </Box>
  )
}

function Field({ label, value, min, max, step, unit, onChange }: { label: string; value: number; min: number; max: number; step: number; unit: string; onChange: (n: number) => void }) {
  const id = label.replace(/\s+/g, '-')
  return (
    <Box>
      <Stack direction="row" justifyContent="space-between">
        <Typography id={id} variant="body2" sx={{ fontWeight: 500 }}>{label}</Typography>
        <Typography variant="body2" sx={{ fontWeight: 700, fontVariantNumeric: 'tabular-nums' }}>{value} {unit}</Typography>
      </Stack>
      <Slider aria-labelledby={id} value={value} min={min} max={max} step={step} onChange={(_, v) => onChange(v as number)} color="secondary" />
    </Box>
  )
}

function Row({ k, v }: { k: string; v: string }) {
  return (
    <Stack direction="row" justifyContent="space-between" sx={{ borderBottom: '1px solid rgba(255,255,255,0.12)', pb: 1 }}>
      <Typography variant="body2" sx={{ color: 'rgba(255,255,255,0.78)' }}>{k}</Typography>
      <Typography variant="body2" sx={{ fontWeight: 600, fontVariantNumeric: 'tabular-nums' }}>{v}</Typography>
    </Stack>
  )
}
