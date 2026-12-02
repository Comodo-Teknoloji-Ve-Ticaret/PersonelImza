import { Alert, Box, Card, InputAdornment, LinearProgress, MenuItem, Stack, Table, TableBody, TableCell, TableHead, TablePagination, TableRow, TextField, Typography } from '@mui/material'
import SearchIcon from '@mui/icons-material/Search'
import { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, qs } from '../../api/client'
import type { Paged, ProcessItem, ProcessStatus } from '../../api/types'
import { Loading } from '../components/Loading'
import { d, EmptyState, PageHeader, StatusChip, useLoad } from '../components/ui'

const statuses: [ProcessStatus | '', string][] = [
  ['', 'Tümü'], ['Sent', 'Gönderildi'], ['Opened', 'Link açıldı'], ['InProgress', 'Devam ediyor'], ['AwaitingEmployer', 'İşveren imzası bekliyor'], ['Completed', 'Tamamlandı'], ['Rejected', 'Reddedildi'], ['Cancelled', 'İptal'],
]

export default function ProcessesPage() {
  const [params, setParams] = useSearchParams()
  const initial = statuses.some(([s]) => s === params.get('durum')) ? (params.get('durum') as ProcessStatus) : ''
  const [status, setStatus] = useState<ProcessStatus | ''>(initial)
  const [search, setSearch] = useState('')
  const [term, setTerm] = useState('')
  const [page, setPage] = useState(0)
  const nav = useNavigate()
  useEffect(() => { const t = setTimeout(() => { setTerm(search); setPage(0) }, 300); return () => clearTimeout(t) }, [search])
  const { data, error } = useLoad(() => api.get<Paged<ProcessItem>>(`/processes${qs({ status, search: term, page: page + 1, pageSize: 25 })}`), [status, term, page])

  return (
    <>
      <PageHeader title="İmza süreçleri" subtitle="Personele gönderilen evrak setleri ve durumları" />
      <Card>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ p: 2 }}>
          <TextField id="p-search" placeholder="Personel adı" value={search} onChange={(e) => setSearch(e.target.value)} sx={{ maxWidth: 320 }}
            slotProps={{ input: { startAdornment: <InputAdornment position="start"><SearchIcon fontSize="small" /></InputAdornment> } }} />
          <TextField id="p-status" select label="Durum" value={status} sx={{ maxWidth: 260 }}
            onChange={(e) => { setStatus(e.target.value as ProcessStatus | ''); setPage(0); setParams(e.target.value ? { durum: e.target.value } : {}) }}>
            {statuses.map(([v, l]) => <MenuItem key={v} value={v}>{l}</MenuItem>)}
          </TextField>
        </Stack>
        {error && <Alert severity="error" sx={{ m: 2 }}>{error}</Alert>}
        {!data ? <Loading /> : data.items.length === 0 ? (
          <EmptyState title="Süreç bulunamadı" text="Personel sayfasından bir personele evrak gönderdiğinizde süreç burada görünür." />
        ) : (
          <>
            <Box sx={{ overflowX: 'auto' }}>
              <Table>
                <TableHead><TableRow><TableCell>Personel</TableCell><TableCell>Evrak seti</TableCell><TableCell sx={{ minWidth: 150 }}>Personel ilerlemesi</TableCell><TableCell>Durum</TableCell><TableCell>Gönderim</TableCell><TableCell>Son geçerlilik</TableCell></TableRow></TableHead>
                <TableBody>
                  {data.items.map((p) => (
                    <TableRow key={p.id} hover sx={{ cursor: 'pointer' }} onClick={() => nav(`/panel/surecler/${p.id}`)}>
                      <TableCell sx={{ fontWeight: 500 }}>{p.employeeName}<Typography variant="caption" display="block" color="text.secondary">{p.position}</Typography></TableCell>
                      <TableCell>{p.packageName}</TableCell>
                      <TableCell>
                        <Stack direction="row" spacing={1} alignItems="center">
                          <LinearProgress variant="determinate" value={(p.employeeDoneCount / p.documentCount) * 100} color="secondary" sx={{ flex: 1, height: 6, borderRadius: 3 }} />
                          <Typography variant="caption" sx={{ fontVariantNumeric: 'tabular-nums' }}>{p.employeeDoneCount}/{p.documentCount}</Typography>
                        </Stack>
                      </TableCell>
                      <TableCell><StatusChip status={p.status} expired={p.isExpired} locked={p.isLocked} /></TableCell>
                      <TableCell>{d(p.createdAt)}</TableCell>
                      <TableCell>{p.completedAt ? '—' : d(p.expiresAt)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </Box>
            <TablePagination component="div" count={data.total} page={page} rowsPerPage={25} rowsPerPageOptions={[25]} onPageChange={(_, p) => setPage(p)} />
          </>
        )}
      </Card>
    </>
  )
}
