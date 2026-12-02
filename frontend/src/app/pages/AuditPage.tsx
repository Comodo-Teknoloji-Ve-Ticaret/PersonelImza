import { Box, Card, MenuItem, Stack, Table, TableBody, TableCell, TableHead, TablePagination, TableRow, TextField, Typography } from '@mui/material'
import { useState } from 'react'
import { api, qs } from '../../api/client'
import type { Audit, Paged } from '../../api/types'
import { Loading } from '../components/Loading'
import { dt, PageHeader, useLoad } from '../components/ui'

const groups: [string, string][] = [['', 'Tümü'], ['auth', 'Giriş ve oturum'], ['process', 'İmza süreçleri'], ['sign', 'Personel ekranı'], ['employee', 'Personel kayıtları'], ['template', 'Belgeler'], ['user', 'Kullanıcılar'], ['company', 'Şirket']]

export default function AuditPage() {
  const [action, setAction] = useState('')
  const [page, setPage] = useState(0)
  const { data } = useLoad(() => api.get<Paged<Audit>>(`/audit${qs({ action, page: page + 1, pageSize: 50 })}`), [action, page])
  return (
    <>
      <PageHeader title="Denetim kaydı" subtitle="Kim, ne zaman, ne yaptı. Kayıtlar silinemez." />
      <Card>
        <Stack direction="row" sx={{ p: 2 }}>
          <TextField id="a-group" select label="İşlem türü" value={action} onChange={(e) => { setAction(e.target.value); setPage(0) }} sx={{ maxWidth: 260 }}>
            {groups.map(([v, l]) => <MenuItem key={v} value={v}>{l}</MenuItem>)}
          </TextField>
        </Stack>
        {!data ? <Loading /> : (
          <>
            <Box sx={{ overflowX: 'auto' }}>
              <Table size="small">
                <TableHead><TableRow><TableCell>Zaman</TableCell><TableCell>Kullanıcı</TableCell><TableCell>İşlem</TableCell><TableCell>Ayrıntı</TableCell><TableCell>IP</TableCell></TableRow></TableHead>
                <TableBody>
                  {data.items.map((a) => (
                    <TableRow key={a.id}>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{dt(a.createdAt)}</TableCell>
                      <TableCell>{a.userName ?? <Typography variant="caption" color="text.secondary">personel / sistem</Typography>}</TableCell>
                      <TableCell sx={{ fontFamily: 'monospace', fontSize: 12.5 }}>{a.action}</TableCell>
                      <TableCell sx={{ maxWidth: 420, wordBreak: 'break-word' }}>{a.details}</TableCell>
                      <TableCell sx={{ fontFamily: 'monospace', fontSize: 12.5 }}>{a.ip}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </Box>
            <TablePagination component="div" count={data.total} page={page} rowsPerPage={50} rowsPerPageOptions={[50]} onPageChange={(_, p) => setPage(p)} />
          </>
        )}
      </Card>
    </>
  )
}
