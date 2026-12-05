import { Alert, Box, Button, Checkbox, Chip, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, MenuItem, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material'
import UploadFileIcon from '@mui/icons-material/UploadFileOutlined'
import { useEffect, useState } from 'react'
import { api, download } from '../../api/client'
import type { BulkResult, ImportResult, Package, SetupStatus } from '../../api/types'
import { errText, useLoad } from './ui'

/** Excel'den personel yükleme: şablonu indir → doldur → önizle → kaydet. */
export function ImportDialog({ onClose }: { onClose: (created?: number) => void }) {
  const [file, setFile] = useState<File | null>(null)
  const [result, setResult] = useState<ImportResult | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const run = async (dryRun: boolean) => {
    if (!file) return
    setBusy(true); setError('')
    try {
      const form = new FormData(); form.append('file', file)
      const r = await api.post<ImportResult>(`/employees/import?dryRun=${dryRun}`, form)
      if (dryRun) setResult(r); else onClose(r.created)
    } catch (e) { setError(errText(e)) } finally { setBusy(false) }
  }
  const errors = result?.rows.filter((r) => r.error) ?? []
  return (
    <Dialog open onClose={() => onClose()} fullWidth maxWidth="md">
      <DialogTitle>Excel'den personel yükle</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Typography variant="body2" color="text.secondary">
            1) Şablonu indirin, 2) personelinizi doldurun (Ad, Soyad, Cep Telefonu zorunlu), 3) dosyayı seçip kontrol edin. Hatalı satırlar kaydedilmez.
          </Typography>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
            <Button variant="outlined" onClick={() => download('/employees/import/template', 'personel-yukleme-sablonu.xlsx').catch((e) => setError(errText(e)))}>Şablonu indir</Button>
            <Button variant="contained" component="label" startIcon={<UploadFileIcon />}>
              {file ? file.name : 'Excel dosyası seç'}
              <input hidden type="file" accept=".xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" onChange={(e) => { setFile(e.target.files?.[0] ?? null); setResult(null) }} />
            </Button>
            {file && !result && <Button onClick={() => run(true)} disabled={busy}>{busy ? 'Kontrol ediliyor…' : 'Kontrol et'}</Button>}
          </Stack>
          {result && (
            <>
              <Alert severity={errors.length ? 'warning' : 'success'}>
                {result.total} satırdan {result.valid} tanesi kaydedilebilir.{errors.length ? ` ${errors.length} satırda hata var; bunlar atlanacak.` : ''}
              </Alert>
              <Box sx={{ maxHeight: 320, overflow: 'auto' }}>
                <Table size="small" stickyHeader>
                  <TableHead><TableRow><TableCell>Satır</TableCell><TableCell>Ad soyad</TableCell><TableCell>Telefon</TableCell><TableCell>Durum</TableCell></TableRow></TableHead>
                  <TableBody>
                    {result.rows.map((r) => (
                      <TableRow key={r.row}>
                        <TableCell>{r.row}</TableCell><TableCell>{r.name}</TableCell><TableCell>{r.phone}</TableCell>
                        <TableCell>{r.error ? <Typography variant="body2" color="error">{r.error}</Typography> : <Chip size="small" color="success" label="Uygun" />}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </Box>
            </>
          )}
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={() => onClose()}>Vazgeç</Button>
        {result && <Button variant="contained" color="secondary" disabled={busy || result.valid === 0} onClick={() => run(false)}>{result.valid} personeli kaydet</Button>}
      </DialogActions>
    </Dialog>
  )
}

/** Seçilen personellere aynı evrak setini tek seferde gönderir; her kişinin sonucu ayrı gösterilir. */
export function BulkSendDialog({ employees, onClose }: { employees: { id: string; fullName: string }[]; onClose: (sent?: boolean) => void }) {
  const packages = useLoad(() => api.get<Package[]>('/packages'))
  const active = packages.data?.filter((p) => p.isActive) ?? []
  const [packageId, setPackageId] = useState('')
  const setup = useLoad(() => api.get<SetupStatus>('/setup-status'))
  const smsOn = !!setup.data?.smsEnabled
  const [sms, setSms] = useState(true)
  const [email, setEmail] = useState(true)
  const [results, setResults] = useState<BulkResult[] | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  useEffect(() => { if (!packageId && active.length) setPackageId((active.find((p) => p.isDefault) ?? active[0]).id) }, [active, packageId])
  const send = async () => {
    setBusy(true); setError('')
    try { setResults(await api.post<BulkResult[]>('/processes/bulk', { employeeIds: employees.map((e) => e.id), packageId, sendSms: sms, sendEmail: email })) }
    catch (e) { setError(errText(e)) } finally { setBusy(false) }
  }
  const ok = results?.filter((r) => r.success).length ?? 0
  return (
    <Dialog open onClose={() => onClose(!!results)} fullWidth maxWidth="sm">
      <DialogTitle>{results ? 'Gönderim sonucu' : `${employees.length} personele evrak gönder`}</DialogTitle>
      <DialogContent>
        {results ? (
          <Stack spacing={1.5} sx={{ pt: 1 }}>
            <Alert severity={ok === results.length ? 'success' : 'warning'}>{ok} / {results.length} personele gönderildi.</Alert>
            {results.map((r) => (
              <Stack key={r.employeeId} direction="row" spacing={1} alignItems="center">
                <Chip size="small" color={r.success ? 'success' : 'error'} label={r.success ? 'Gönderildi' : 'Gönderilmedi'} />
                <Typography variant="body2" sx={{ fontWeight: 500 }}>{r.employeeName}</Typography>
                {r.error && <Typography variant="caption" color={r.success ? 'warning.main' : 'error'}>{r.error}</Typography>}
              </Stack>
            ))}
          </Stack>
        ) : (
          <Stack spacing={2} sx={{ pt: 1 }}>
            <Typography variant="body2" color="text.secondary">{employees.map((e) => e.fullName).join(', ')}</Typography>
            <TextField id="b-pkg" select label="Evrak seti" value={packageId} onChange={(e) => setPackageId(e.target.value)}>
              {active.map((p) => <MenuItem key={p.id} value={p.id}>{p.name} — {p.items.length} belge, {p.pageCount} sayfa</MenuItem>)}
            </TextField>
            {smsOn ? <>
              <FormControlLabel control={<Checkbox checked={sms} onChange={(e) => setSms(e.target.checked)} />} label="SMS ile gönder" />
              <FormControlLabel control={<Checkbox checked={email} onChange={(e) => setEmail(e.target.checked)} />} label="E-postası kayıtlı olanlara e-posta da gönder" />
            </> : <Alert severity="info">Link ve giriş kodu e-postayla gönderilecek (SMS gönderimi kapalı). E-posta adresi olmayan personele gönderilmez.</Alert>}
            {error && <Alert severity="error">{error}</Alert>}
          </Stack>
        )}
      </DialogContent>
      <DialogActions>
        {results ? <Button variant="contained" onClick={() => onClose(true)}>Kapat</Button> : (
          <>
            <Button onClick={() => onClose()}>Vazgeç</Button>
            <Button variant="contained" color="secondary" onClick={send} disabled={busy || !packageId}>{busy ? 'Gönderiliyor…' : 'Gönder'}</Button>
          </>
        )}
      </DialogActions>
    </Dialog>
  )
}
