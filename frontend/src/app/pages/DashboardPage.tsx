import { Alert, Box, Button, Card, CardContent, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material'
import { LineChart } from '@mui/x-charts/LineChart'
import { Link, useNavigate } from 'react-router-dom'
import { api } from '../../api/client'
import type { Dashboard, SetupStatus } from '../../api/types'
import { colors } from '../../theme'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { d, EmptyState, PageHeader, StatusChip, useLoad } from '../components/ui'

export default function DashboardPage() {
  const { data, error } = useLoad(() => api.get<Dashboard>('/dashboard'))
  const setup = useLoad(() => api.get<SetupStatus>('/setup-status'))
  const { can } = useAuth()
  const nav = useNavigate()
  if (error) return <Alert severity="error">{error}</Alert>
  if (!data) return <Loading />
  const tiles: [string, number, string, string?][] = [
    ['Personelde bekleyen', data.activeProcesses, 'Personelin imzası bekleniyor', '/panel/surecler'],
    ['İşveren imzası bekliyor', data.awaitingEmployer, 'Karşı imzanızı bekleyen', '/panel/surecler?durum=AwaitingEmployer'],
    ['Bu ay tamamlanan', data.completedThisMonth, 'Arşive giren dosya'],
    ['Kâğıtsız onaylanan sayfa', data.pagesSigned, 'Basılmayan sayfa'],
  ]
  return (
    <>
      <PageHeader title="Özet" subtitle={`${data.employees} aktif personel kaydı`}
        actions={can('Owner', 'HrManager') && <Button variant="contained" color="secondary" component={Link} to="/panel/personel?yeni=1">Yeni personele evrak gönder</Button>} />
      {setup.data && setup.data.simulationAllowed && (!setup.data.smsConfigured || !setup.data.mobileSignConfigured) && (
        <Alert severity="info" sx={{ mb: 3 }}>
          Demo ortamı: {setup.data.smsConfigured ? '' : 'SMS gönderimleri '}{!setup.data.smsConfigured && !setup.data.mobileSignConfigured ? 've ' : ''}
          {setup.data.mobileSignConfigured ? '' : 'mobil imza '}simülasyonla çalışıyor. Simüle edilen imzaların hukuki geçerliliği yoktur.
        </Alert>
      )}
      {data.rejected > 0 && <Alert severity="error" sx={{ mb: 3 }} action={<Button color="inherit" size="small" onClick={() => nav('/panel/surecler?durum=Rejected')}>Gör</Button>}>{data.rejected} personel bazı belgeleri onaylamadı. Gerekçeleri görüp personelle iletişime geçin.</Alert>}
      {data.expiringSoon > 0 && <Alert severity="warning" sx={{ mb: 3 }}>{data.expiringSoon} sürecin linki 2 gün içinde doluyor. Gerekirse yeni link gönderin.</Alert>}
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr 1fr', lg: 'repeat(4, 1fr)' }, mb: 3 }}>
        {tiles.map(([t, v, s, to]) => (
          <Card key={t} sx={{ cursor: to ? 'pointer' : 'default' }} onClick={() => to && nav(to)}>
            <CardContent>
              <Typography variant="body2" color="text.secondary">{t}</Typography>
              <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: 32, fontVariantNumeric: 'tabular-nums', color: t.startsWith('İşveren') && v > 0 ? colors.legal : colors.ink }}>{v.toLocaleString('tr-TR')}</Typography>
              <Typography variant="caption" color="text.secondary">{s}</Typography>
            </CardContent>
          </Card>
        ))}
      </Box>
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', lg: '1.4fr 1fr' } }}>
        <Card>
          <CardContent>
            <Typography variant="h6" component="h2">Son süreçler</Typography>
            {data.recent.length === 0 ? (
              <EmptyState title="Henüz süreç yok" text="Personel ekleyip evrak setini gönderdiğinizde burada görünür." />
            ) : (
              <Box sx={{ overflowX: 'auto' }}>
                <Table size="small">
                  <TableHead><TableRow><TableCell>Personel</TableCell><TableCell>İlerleme</TableCell><TableCell>Durum</TableCell><TableCell>Gönderim</TableCell></TableRow></TableHead>
                  <TableBody>
                    {data.recent.map((p) => (
                      <TableRow key={p.id} hover sx={{ cursor: 'pointer' }} onClick={() => nav(`/panel/surecler/${p.id}`)}>
                        <TableCell sx={{ fontWeight: 500 }}>{p.employeeName}</TableCell>
                        <TableCell sx={{ fontVariantNumeric: 'tabular-nums' }}>{p.employeeDoneCount}/{p.documentCount}</TableCell>
                        <TableCell><StatusChip status={p.status} expired={p.isExpired} locked={p.isLocked} /></TableCell>
                        <TableCell>{d(p.createdAt)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </Box>
            )}
          </CardContent>
        </Card>
        <Card>
          <CardContent>
            <Typography variant="h6" component="h2">Son 30 gün</Typography>
            <Stack direction="row" spacing={2} sx={{ mt: 1 }}><Legend c={colors.inkSoft} t="Gönderilen" /><Legend c={colors.seal} t="Tamamlanan" /></Stack>
            <LineChart height={240} margin={{ left: 0, right: 10, top: 10, bottom: 0 }}
              xAxis={[{ scaleType: 'point', data: data.last30Days.map((x) => x.day.slice(8, 10) + '.' + x.day.slice(5, 7)), tickInterval: (_v: string, i: number) => i % 5 === 0 }]}
              yAxis={[{ tickMinStep: 1, width: 28 }]}
              series={[
                { data: data.last30Days.map((x) => x.sent), color: colors.inkSoft, label: 'Gönderilen', showMark: false },
                { data: data.last30Days.map((x) => x.completed), color: colors.seal, label: 'Tamamlanan', showMark: false, area: true },
              ]}
              hideLegend skipAnimation grid={{ horizontal: true }} />
          </CardContent>
        </Card>
      </Box>
    </>
  )
}

function Legend({ c, t }: { c: string; t: string }) {
  return <Stack direction="row" spacing={0.8} alignItems="center"><Box sx={{ width: 10, height: 10, borderRadius: '50%', bgcolor: c }} /><Typography variant="caption">{t}</Typography></Stack>
}
