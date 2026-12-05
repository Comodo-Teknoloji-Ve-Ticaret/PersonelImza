import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, Typography } from '@mui/material'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdfOutlined'
import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, download } from '../../api/client'
import type { Employee, EmployeeFile } from '../../api/types'
import { colors } from '../../theme'
import { Loading } from './Loading'
import { errText, useLoad, useNotify } from './ui'

/** Personelin imza ekranında yüklediği belgeler (sabıka kaydı, kimlik vb.). */
export function EmployeeFilesDialog({ employee, onClose }: { employee: Employee; onClose: () => void }) {
  const { data, error } = useLoad(() => api.get<EmployeeFile[]>(`/employees/${employee.id}/uploads`), [employee.id])
  const nav = useNavigate()
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="md">
      <DialogTitle>{employee.fullName} · Evrakları</DialogTitle>
      <DialogContent>
        {error && <Alert severity="error">{error}</Alert>}
        {!data ? <Loading /> : data.length === 0 ? (
          <Typography color="text.secondary">Bu personel henüz belge yüklemedi. Belgeler, personel imza linkindeki bilgi formunu doldururken yüklenir.</Typography>
        ) : (
          <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr', md: '1fr 1fr 1fr' } }}>
            {data.map((f) => <FileCard key={f.fileId} file={f} />)}
          </Box>
        )}
      </DialogContent>
      <DialogActions>
        {employee.lastProcessId && <Button onClick={() => nav(`/panel/surecler/${employee.lastProcessId}`)}>Son sürece git</Button>}
        <Button onClick={onClose}>Kapat</Button>
      </DialogActions>
    </Dialog>
  )
}

function FileCard({ file }: { file: EmployeeFile }) {
  const notify = useNotify()
  const [url, setUrl] = useState<string | null>(null)
  const path = `/processes/${file.processId}/files/${file.fileId}`
  useEffect(() => {
    let u: string | null = null
    api.get<Blob>(path).then((b) => { u = URL.createObjectURL(b); setUrl(u) }).catch(() => {})
    return () => { if (u) URL.revokeObjectURL(u) }
  }, [path])
  const pdf = file.contentType === 'application/pdf'
  return (
    <Box sx={{ border: `1px solid ${colors.line}`, borderRadius: 2, overflow: 'hidden', bgcolor: '#fff', display: 'flex', flexDirection: 'column' }}>
      <Box sx={{ height: 170, bgcolor: colors.ground, display: 'grid', placeItems: 'center', cursor: url ? 'pointer' : 'default' }} onClick={() => url && window.open(url, '_blank')}>
        {pdf ? <PictureAsPdfIcon sx={{ fontSize: 56, color: 'text.secondary' }} />
          : url && <Box component="img" src={url} alt={file.label} sx={{ maxHeight: 170, maxWidth: '100%', objectFit: 'contain' }} />}
      </Box>
      <Stack spacing={0.25} sx={{ p: 1.5, flex: 1 }}>
        <Typography sx={{ fontWeight: 600 }}>{file.label}</Typography>
        <Typography variant="caption" color="text.secondary">
          {new Date(file.uploadedAt).toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' })} · {pdf ? 'PDF' : 'Fotoğraf'} · {Math.max(1, Math.round(file.size / 1024))} KB
        </Typography>
        <Typography variant="caption" color="text.secondary">{file.packageName}</Typography>
      </Stack>
      <Stack direction="row" spacing={1} sx={{ px: 1.5, pb: 1.5 }}>
        <Button size="small" variant="outlined" disabled={!url} onClick={() => url && window.open(url, '_blank')}>Görüntüle</Button>
        <Button size="small" onClick={() => download(path, file.fileName).catch((e) => notify(errText(e), 'error'))}>İndir</Button>
      </Stack>
    </Box>
  )
}
