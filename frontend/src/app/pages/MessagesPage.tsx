import { Box, Card, Chip, Table, TableBody, TableCell, TableHead, TablePagination, TableRow } from '@mui/material'
import { useState } from 'react'
import { api, qs } from '../../api/client'
import type { Message, Paged } from '../../api/types'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { dt, PageHeader, useLoad } from '../components/ui'

export default function MessagesPage() {
  const { user } = useAuth()
  const [page, setPage] = useState(0)
  const path = user?.role === 'PlatformAdmin' ? '/platform/messages' : '/messages'
  const { data } = useLoad(() => api.get<Paged<Message>>(`${path}${qs({ page: page + 1, pageSize: 50 })}`), [page])
  return (
    <>
      <PageHeader title="Giden mesajlar" subtitle="SMS ve e-postalar. Doğrulama kodları kayıtta maskelenir." />
      <Card>
        {!data ? <Loading /> : (
          <>
            <Box sx={{ overflowX: 'auto' }}>
              <Table size="small">
                <TableHead><TableRow><TableCell>Zaman</TableCell><TableCell>Kanal</TableCell><TableCell>Alıcı</TableCell><TableCell>İçerik</TableCell><TableCell>Durum</TableCell></TableRow></TableHead>
                <TableBody>
                  {data.items.map((m) => (
                    <TableRow key={m.id}>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{dt(m.createdAt)}</TableCell>
                      <TableCell>{m.channel === 'Sms' ? 'SMS' : 'E-posta'}</TableCell>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{m.to}</TableCell>
                      <TableCell sx={{ maxWidth: 480 }}>{m.subject && <b>{m.subject}: </b>}{m.body.length > 200 ? m.body.slice(0, 200) + '…' : m.body}{m.error && <Box sx={{ color: 'error.main', fontSize: 12 }}>{m.error}</Box>}</TableCell>
                      <TableCell><Chip size="small" label={m.status === 'Sent' ? 'Gönderildi' : m.status === 'Simulated' ? 'Simülasyon' : 'Başarısız'} color={m.status === 'Sent' ? 'success' : m.status === 'Failed' ? 'error' : 'default'} /></TableCell>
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
