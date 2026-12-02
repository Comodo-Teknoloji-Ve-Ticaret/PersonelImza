import { Alert, Box, Button, Card, CardContent, Chip, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, download, qs } from '../../api/client'
import type { Report } from '../../api/types'
import { colors } from '../../theme'
import { Loading } from '../components/Loading'
import { d, EmptyState, errText, PageHeader, StatusChip, useLoad, useNotify } from '../components/ui'

const iso = (x: Date) => x.toISOString().slice(0, 10)

export default function ReportsPage() {
  const [from, setFrom] = useState(iso(new Date(Date.now() - 30 * 864e5)))
  const [to, setTo] = useState(iso(new Date()))
  const { data, error } = useLoad(() => api.get<Report>(`/reports${qs({ from, to })}`), [from, to])
  const nav = useNavigate()
  const notify = useNotify()
  const tiles: [string, number | string, string?][] = data ? [
    ['Gönderilen', data.sent], ['Tamamlanan', data.completed], ['Personelde bekleyen', data.pending],
    ['İşveren imzası bekleyen', data.awaitingEmployer, data.awaitingEmployer ? colors.legal : undefined],
    ['Reddedilen', data.rejected, data.rejected ? colors.legal : undefined],
    ['Ortalama tamamlanma', data.avgHoursToComplete === null ? '—' : data.avgHoursToComplete < 48 ? `${data.avgHoursToComplete} saat` : `${(data.avgHoursToComplete / 24).toFixed(1)} gün`],
  ] : []
  return (
    <>
      <PageHeader title="Raporlar" subtitle="Seçilen tarihlerde gönderilen süreçler"
        actions={<>
          <TextField id="r-from" type="date" label="Başlangıç" value={from} onChange={(e) => setFrom(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} sx={{ width: 170 }} />
          <TextField id="r-to" type="date" label="Bitiş" value={to} onChange={(e) => setTo(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} sx={{ width: 170 }} />
          <Button variant="outlined" onClick={() => download(`/reports/export${qs({ from, to })}`, `personel-imza-rapor-${to}.xlsx`).catch((e) => notify(errText(e), 'error'))}>Excel'e aktar</Button>
        </>} />
      {error && <Alert severity="error">{error}</Alert>}
      {!data ? <Loading /> : (
        <Stack spacing={3}>
          <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr 1fr', md: 'repeat(3, 1fr)', lg: 'repeat(6, 1fr)' } }}>
            {tiles.map(([t, v, c]) => (
              <Card key={t}><CardContent>
                <Typography variant="body2" color="text.secondary">{t}</Typography>
                <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: 26, fontVariantNumeric: 'tabular-nums', color: c ?? colors.ink }}>{v}</Typography>
              </CardContent></Card>
            ))}
          </Box>

          <Card>
            <CardContent>
              <Typography variant="h6" component="h2">Bekleyenler</Typography>
              <Typography variant="body2" color="text.secondary">En uzun bekleyen ve reddedilenler üstte. Satıra tıklayınca süreç açılır.</Typography>
            </CardContent>
            {data.pendingList.length === 0 ? <EmptyState title="Bekleyen yok" text="Bu dönemde gönderilen tüm süreçler tamamlandı veya iptal edildi." /> : (
              <Box sx={{ overflowX: 'auto' }}>
                <Table size="small">
                  <TableHead><TableRow><TableCell>Personel</TableCell><TableCell>Telefon</TableCell><TableCell>Durum</TableCell><TableCell>İlerleme</TableCell><TableCell>Bekleme</TableCell><TableCell>Link</TableCell><TableCell>Hatırlatma</TableCell><TableCell>Ret gerekçesi</TableCell></TableRow></TableHead>
                  <TableBody>
                    {data.pendingList.map((r) => (
                      <TableRow key={r.processId} hover sx={{ cursor: 'pointer' }} onClick={() => nav(`/panel/surecler/${r.processId}`)}>
                        <TableCell sx={{ fontWeight: 500 }}>{r.employeeName}<Typography variant="caption" display="block" color="text.secondary">{r.position}</Typography></TableCell>
                        <TableCell sx={{ whiteSpace: 'nowrap' }}>{r.phone}</TableCell>
                        <TableCell><StatusChip status={r.status} /></TableCell>
                        <TableCell sx={{ fontVariantNumeric: 'tabular-nums' }}>{r.done}/{r.total}</TableCell>
                        <TableCell sx={{ whiteSpace: 'nowrap', color: r.daysWaiting >= 3 ? colors.legal : undefined }}>{r.daysWaiting} gün</TableCell>
                        <TableCell>{r.opened ? <Chip size="small" label="Açıldı" /> : <Chip size="small" color="warning" label="Açılmadı" />}</TableCell>
                        <TableCell>{r.reminders}</TableCell>
                        <TableCell sx={{ maxWidth: 260 }}>{r.rejection ?? '—'}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </Box>
            )}
          </Card>

          <Card>
            <CardContent><Typography variant="h6" component="h2">Belge bazında</Typography>
              <Typography variant="body2" color="text.secondary">Hangi belge en çok reddediliyor, ortalama ne kadar süre okunuyor. Dönem: {d(from)} – {d(to)}</Typography></CardContent>
            <Box sx={{ overflowX: 'auto' }}>
              <Table size="small">
                <TableHead><TableRow><TableCell>Kod</TableCell><TableCell>Belge</TableCell><TableCell align="right">Gönderilen</TableCell><TableCell align="right">Onaylanan</TableCell><TableCell align="right">Reddedilen</TableCell><TableCell align="right">Ort. okuma</TableCell></TableRow></TableHead>
                <TableBody>
                  {data.documents.map((x) => (
                    <TableRow key={x.code}>
                      <TableCell sx={{ fontFamily: 'monospace' }}>{x.code}</TableCell><TableCell>{x.title}</TableCell>
                      <TableCell align="right">{x.sent}</TableCell><TableCell align="right">{x.approved}</TableCell>
                      <TableCell align="right" sx={{ color: x.rejected ? colors.legal : undefined, fontWeight: x.rejected ? 700 : undefined }}>{x.rejected}</TableCell>
                      <TableCell align="right">{x.avgReadSeconds === null ? '—' : x.avgReadSeconds < 60 ? `${x.avgReadSeconds} sn` : `${Math.round(x.avgReadSeconds / 60)} dk`}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </Box>
          </Card>
        </Stack>
      )}
    </>
  )
}
