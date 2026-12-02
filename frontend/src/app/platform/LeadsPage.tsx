import { Box, Card, MenuItem, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { api } from '../../api/client'
import type { Lead } from '../../api/types'
import { Loading } from '../components/Loading'
import { dt, EmptyState, PageHeader, useLoad, useNotify } from '../components/ui'

const statuses: [Lead['status'], string][] = [['New', 'Yeni'], ['Contacted', 'Arandı'], ['Won', 'Müşteri oldu'], ['Lost', 'Olumsuz']]

export default function LeadsPage() {
  const { data, setData } = useLoad(() => api.get<Lead[]>('/platform/leads'))
  const notify = useNotify()
  const update = async (l: Lead, status: Lead['status']) => {
    await api.put(`/platform/leads/${l.id}`, { status, notes: l.notes })
    setData(data!.map((x) => (x.id === l.id ? { ...x, status } : x)))
    notify('Güncellendi')
  }
  return (
    <>
      <PageHeader title="Demo talepleri" subtitle="Tanıtım sitesindeki formdan gelen talepler" />
      <Card>
        {!data ? <Loading /> : data.length === 0 ? <EmptyState title="Henüz talep yok" text="Sitedeki demo formu doldurulduğunda burada görünür." /> : (
          <Box sx={{ overflowX: 'auto' }}>
            <Table size="small">
              <TableHead><TableRow><TableCell>Zaman</TableCell><TableCell>Kişi / şirket</TableCell><TableCell>İletişim</TableCell><TableCell>Çalışan</TableCell><TableCell>Kaynak</TableCell><TableCell>Durum</TableCell></TableRow></TableHead>
              <TableBody>
                {data.map((l) => (
                  <TableRow key={l.id}>
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>{dt(l.createdAt)}</TableCell>
                    <TableCell><b>{l.fullName}</b><Typography variant="caption" display="block">{l.companyName}</Typography>{l.message && <Typography variant="caption" display="block" color="text.secondary">{l.message}</Typography>}</TableCell>
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>{l.phone}<Typography variant="caption" display="block">{l.email}</Typography></TableCell>
                    <TableCell>{l.employeeCount ?? '—'}</TableCell>
                    <TableCell>{l.source ?? '—'}</TableCell>
                    <TableCell><TextField id={`lead-${l.id}`} select value={l.status} onChange={(e) => update(l, e.target.value as Lead['status'])} sx={{ minWidth: 140 }}>
                      {statuses.map(([v, t]) => <MenuItem key={v} value={v}>{t}</MenuItem>)}</TextField></TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </Box>
        )}
      </Card>
    </>
  )
}
