import { Alert, Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, MenuItem, Stack, TextField, Typography } from '@mui/material'
import UploadFileIcon from '@mui/icons-material/UploadFileOutlined'
import { useState } from 'react'
import { api } from '../../api/client'
import type { Method, Template } from '../../api/types'
import { errText, methodLabel } from './ui'

/** Şirketin kendi PDF'iyle yeni belge. Gönderimde her sayfaya personelin adı soyadı ve T.C. kimlik no'su basılır. */
export function PdfUploadDialog({ onClose }: { onClose: (created?: Template) => void }) {
  const [f, setF] = useState({ code: '', title: '', category: '', method: 'Approval' as Method, requiresEmployerSignature: false, legalNote: '' })
  const [file, setFile] = useState<File | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const save = async () => {
    if (!file) { setError('PDF dosyasını seçin.'); return }
    setBusy(true); setError('')
    try {
      const form = new FormData()
      for (const [k, v] of Object.entries(f)) form.append(k, String(v))
      form.append('file', file)
      onClose(await api.post<Template>('/templates/pdf', form))
    } catch (e) { setError(errText(e)) } finally { setBusy(false) }
  }
  return (
    <Dialog open onClose={() => onClose()} fullWidth maxWidth="sm">
      <DialogTitle>Kendi PDF'inizi yükleyin</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Typography variant="body2" color="text.secondary">
            Personele gönderildiğinde PDF'in her sayfasının altına personelin adı soyadı, T.C. kimlik numarası, görevi ve işe başlama tarihi otomatik basılır.
            Sayfanın en altındaki yaklaşık 0,5 cm'lik şerit bu bilgi için kullanılır.
          </Typography>
          <Button variant="outlined" component="label" startIcon={<UploadFileIcon />}>
            {file ? `${file.name} (${(file.size / 1024 / 1024).toFixed(1)} MB)` : 'PDF seç (en fazla 20 MB)'}
            <input hidden type="file" accept="application/pdf,.pdf" onChange={(e) => { const x = e.target.files?.[0] ?? null; setFile(x); if (x && !f.title) setF({ ...f, title: x.name.replace(/\.pdf$/i, '') }) }} />
          </Button>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField id="pu-code" label="Kod" value={f.code} onChange={(e) => setF({ ...f, code: e.target.value.toUpperCase() })} helperText="Örn. IGE-20" />
            <TextField id="pu-cat" label="Kategori" value={f.category} onChange={(e) => setF({ ...f, category: e.target.value })} />
          </Stack>
          <TextField id="pu-title" label="Belge adı" value={f.title} onChange={(e) => setF({ ...f, title: e.target.value })} />
          <TextField id="pu-method" select label="İmza yöntemi" value={f.method} onChange={(e) => setF({ ...f, method: e.target.value as Method })}>
            {(Object.keys(methodLabel) as Method[]).map((m) => <MenuItem key={m} value={m}>{methodLabel[m]}</MenuItem>)}
          </TextField>
          <FormControlLabel control={<Checkbox checked={f.requiresEmployerSignature} onChange={(e) => setF({ ...f, requiresEmployerSignature: e.target.checked })} />} label="İşveren de imzalar (karşı imza)" />
          <TextField id="pu-note" label="Personele gösterilecek not (isteğe bağlı)" value={f.legalNote} onChange={(e) => setF({ ...f, legalNote: e.target.value })} />
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions><Button onClick={() => onClose()}>Vazgeç</Button><Button variant="contained" color="secondary" onClick={save} disabled={busy}>{busy ? 'Yükleniyor…' : 'Yükle'}</Button></DialogActions>
    </Dialog>
  )
}
