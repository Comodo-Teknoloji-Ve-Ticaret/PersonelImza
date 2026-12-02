import { Alert, Box, Button, Card, FormControlLabel, Stack, Switch, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api } from '../../api/client'
import type { TemplateItem } from '../../api/types'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { d, EmptyState, errText, MethodChip, PageHeader, useLoad, useNotify } from '../components/ui'

export default function TemplatesPage() {
  const { can } = useAuth()
  const nav = useNavigate()
  const notify = useNotify()
  const [all, setAll] = useState(false)
  const { data, error, reload } = useLoad(() => api.get<TemplateItem[]>(`/templates?all=${all}`), [all])
  const install = async () => {
    try { await api.post('/templates/library'); notify('Hazır belgeler kuruldu'); reload() } catch (e) { notify(errText(e), 'error') }
  }
  return (
    <>
      <PageHeader title="Belgeler" subtitle="Personele onaylatılan metinler. Her değişiklik yeni sürüm açar."
        actions={can('Owner', 'HrManager') && <Button variant="contained" color="secondary" component={Link} to="/panel/belgeler/yeni">Yeni belge</Button>} />
      <Alert severity="info" sx={{ mb: 2 }}>Hazır metinler örnektir. Kullanmadan önce iş hukukçunuza kontrol ettirin; yöntemi (onay, mobil imza vb.) her belge için ayrı seçebilirsiniz.</Alert>
      <Card>
        <Stack direction="row" sx={{ p: 2 }}><FormControlLabel control={<Switch checked={all} onChange={(e) => setAll(e.target.checked)} />} label="Pasif belgeleri de göster" /></Stack>
        {error && <Alert severity="error" sx={{ m: 2 }}>{error}</Alert>}
        {!data ? <Loading /> : data.length === 0 ? (
          <EmptyState title="Henüz belge yok" text="14 hazır işe giriş belgesini tek tıkla kurabilir veya kendi belgenizi ekleyebilirsiniz."
            action={can('Owner') && <Button variant="contained" onClick={install}>Hazır belgeleri kur</Button>} />
        ) : (
          <Box sx={{ overflowX: 'auto' }}>
            <Table>
              <TableHead><TableRow><TableCell>Kod</TableCell><TableCell>Belge</TableCell><TableCell>Yöntem</TableCell><TableCell>Sayfa</TableCell><TableCell>Sürüm</TableCell><TableCell>Güncelleme</TableCell></TableRow></TableHead>
              <TableBody>
                {data.map((t) => (
                  <TableRow key={t.id} hover sx={{ cursor: 'pointer', opacity: t.isActive ? 1 : 0.55 }} onClick={() => nav(`/panel/belgeler/${t.id}`)}>
                    <TableCell sx={{ fontFamily: 'monospace' }}>{t.code}</TableCell>
                    <TableCell sx={{ fontWeight: 500 }}>{t.title}{t.requiresEmployerSignature && <Typography variant="caption" display="block" color="error">İşveren de imzalar</Typography>}</TableCell>
                    <TableCell><MethodChip method={t.method} /></TableCell>
                    <TableCell>{t.pageCount}</TableCell>
                    <TableCell>{t.currentVersion}</TableCell>
                    <TableCell>{d(t.updatedAt)}</TableCell>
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
