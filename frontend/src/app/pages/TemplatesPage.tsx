import { Alert, Box, Button, Card, Chip, FormControlLabel, Stack, Switch, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api } from '../../api/client'
import type { TemplateItem } from '../../api/types'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { d, EmptyState, errText, MethodChip, PageHeader, useLoad, useNotify } from '../components/ui'
import { PdfUploadDialog } from '../components/PdfUploadDialog'

export default function TemplatesPage() {
  const { can } = useAuth()
  const nav = useNavigate()
  const notify = useNotify()
  const [all, setAll] = useState(false)
  const [upload, setUpload] = useState(false)
  const { data, error, reload } = useLoad(() => api.get<TemplateItem[]>(`/templates?all=${all}`), [all])
  const install = async () => {
    try { await api.post('/templates/library'); notify('Hazır belgeler kuruldu'); reload() } catch (e) { notify(errText(e), 'error') }
  }
  return (
    <>
      <PageHeader title="Belgeler" subtitle="Personele onaylatılan metinler. Her değişiklik yeni sürüm açar."
        actions={can('Owner', 'HrManager') && <>
          <Button variant="contained" color="secondary" onClick={() => setUpload(true)}>Kendi PDF'inizi yükleyin</Button>
          <Button variant="outlined" component={Link} to="/panel/belgeler/yeni">Metin olarak yaz</Button>
        </>} />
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
                    <TableCell sx={{ fontWeight: 500 }}>{t.title}{t.source === 'Pdf' && <Chip size="small" label="PDF" variant="outlined" sx={{ ml: 1 }} />}{t.requiresEmployerSignature && <Typography variant="caption" display="block" color="error">İşveren de imzalar</Typography>}</TableCell>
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
      {upload && <PdfUploadDialog onClose={(t) => { setUpload(false); if (t) { notify('PDF yüklendi'); nav(`/panel/belgeler/${t.id}`) } }} />}
    </>
  )
}
