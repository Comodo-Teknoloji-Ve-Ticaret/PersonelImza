import { Alert, Box, Button, Card, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, IconButton, InputAdornment, MenuItem, Stack, Switch, Table, TableBody, TableCell, TableHead, TablePagination, TableRow, TextField, Tooltip, Typography } from '@mui/material'
import SearchIcon from '@mui/icons-material/Search'
import EditIcon from '@mui/icons-material/EditOutlined'
import SendIcon from '@mui/icons-material/SendOutlined'
import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import FolderIcon from '@mui/icons-material/FolderOpenOutlined'
import { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, ApiError, qs } from '../../api/client'
import type { CreatedProcess, Employee, Package, Paged, SetupStatus } from '../../api/types'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { EmptyState, errText, PageHeader, StatusChip, useLoad, useNotify } from '../components/ui'
import { BulkSendDialog, ImportDialog } from '../components/EmployeeBulk'
import { EmployeeFilesDialog } from '../components/EmployeeFilesDialog'

export default function EmployeesPage() {
  const { can } = useAuth()
  const write = can('Owner', 'HrManager')
  const [params, setParams] = useSearchParams()
  const [search, setSearch] = useState('')
  const [term, setTerm] = useState('')
  const [archived, setArchived] = useState(false)
  const [page, setPage] = useState(0)
  const [edit, setEdit] = useState<Employee | 'new' | null>(params.get('yeni') ? 'new' : null)
  const [send, setSend] = useState<Employee | null>(null)
  const [files, setFiles] = useState<Employee | null>(null)
  const [selected, setSelected] = useState<Record<string, Employee>>({})
  const [bulk, setBulk] = useState(false)
  const [importing, setImporting] = useState(false)
  const notify = useNotify()
  const selectedList = Object.values(selected)
  const toggle = (e: Employee) => setSelected((s) => { const n = { ...s }; if (n[e.id]) delete n[e.id]; else n[e.id] = e; return n })
  const nav = useNavigate()
  useEffect(() => { const t = setTimeout(() => { setTerm(search); setPage(0) }, 300); return () => clearTimeout(t) }, [search])
  const { data, error, reload } = useLoad(() => api.get<Paged<Employee>>(`/employees${qs({ search: term, archived, page: page + 1, pageSize: 25 })}`), [term, archived, page])

  return (
    <>
      <PageHeader title="Personel" subtitle="Evrak göndereceğiniz kişiler"
        actions={write && <>
          {selectedList.length > 0 && <Button variant="contained" color="secondary" onClick={() => setBulk(true)}>Seçilen {selectedList.length} kişiye evrak gönder</Button>}
          <Button variant={selectedList.length ? 'outlined' : 'contained'} color="secondary" onClick={() => setEdit('new')}>Personel ekle</Button>
          <Button variant="outlined" onClick={() => setImporting(true)}>Excel'den yükle</Button>
        </>} />
      <Card>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ p: 2 }} alignItems={{ sm: 'center' }}>
          <TextField id="search" placeholder="Ad, görev, departman veya telefon" value={search} onChange={(e) => setSearch(e.target.value)} sx={{ maxWidth: 380 }}
            slotProps={{ input: { startAdornment: <InputAdornment position="start"><SearchIcon fontSize="small" /></InputAdornment> } }} />
          <FormControlLabel control={<Switch checked={archived} onChange={(e) => { setArchived(e.target.checked); setPage(0) }} />} label="Arşivdekiler" />
        </Stack>
        {error && <Alert severity="error" sx={{ m: 2 }}>{error}</Alert>}
        {!data ? <Loading /> : data.items.length === 0 ? (
          <EmptyState title={term ? 'Sonuç yok' : 'Henüz personel yok'} text={term ? 'Aramayı değiştirip tekrar deneyin.' : 'İlk personelinizi ekleyin, ardından evrak setini gönderin.'}
            action={write && !term && <Button variant="contained" onClick={() => setEdit('new')}>Personel ekle</Button>} />
        ) : (
          <>
            <Box sx={{ overflowX: 'auto' }}>
              <Table>
                <TableHead><TableRow>
                  {write && <TableCell padding="checkbox"><Checkbox aria-label="Sayfadakilerin hepsini seç" checked={data.items.length > 0 && data.items.every((e) => selected[e.id])}
                    indeterminate={data.items.some((e) => selected[e.id]) && !data.items.every((e) => selected[e.id])}
                    onChange={(ev) => setSelected((s) => { const n = { ...s }; data.items.forEach((e) => { if (ev.target.checked) n[e.id] = e; else delete n[e.id] }); return n })} /></TableCell>}
                  <TableCell>Ad soyad</TableCell><TableCell>Görev</TableCell><TableCell>Telefon</TableCell><TableCell>T.C. kimlik</TableCell><TableCell>Son süreç</TableCell><TableCell align="right" /></TableRow></TableHead>
                <TableBody>
                  {data.items.map((e) => (
                    <TableRow key={e.id} hover selected={!!selected[e.id]}>
                      {write && <TableCell padding="checkbox"><Checkbox checked={!!selected[e.id]} onChange={() => toggle(e)} aria-label={`${e.fullName} seç`} /></TableCell>}
                      <TableCell sx={{ fontWeight: 500, cursor: 'pointer', '&:hover': { textDecoration: 'underline' } }} onClick={() => setFiles(e)}>{e.fullName}</TableCell>
                      <TableCell>{e.position ?? '—'}{e.department ? <Typography variant="caption" display="block" color="text.secondary">{e.department}</Typography> : null}</TableCell>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{e.phoneDisplay}</TableCell>
                      <TableCell sx={{ fontFamily: 'monospace' }}>{e.nationalIdMasked}</TableCell>
                      <TableCell>{e.lastProcessStatus ? <Box sx={{ cursor: 'pointer' }} onClick={() => nav(`/panel/surecler/${e.lastProcessId}`)}><StatusChip status={e.lastProcessStatus} /></Box> : '—'}</TableCell>
                      <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                        <Tooltip title="Evrakları göster"><IconButton onClick={() => setFiles(e)} aria-label={`${e.fullName} evraklarını göster`}><FolderIcon /></IconButton></Tooltip>
                        {write && <Tooltip title="Evrak gönder"><IconButton onClick={() => setSend(e)} aria-label={`${e.fullName} için evrak gönder`}><SendIcon /></IconButton></Tooltip>}
                        {write && <Tooltip title="Düzenle"><IconButton onClick={() => setEdit(e)} aria-label={`${e.fullName} düzenle`}><EditIcon /></IconButton></Tooltip>}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </Box>
            <TablePagination component="div" count={data.total} page={page} rowsPerPage={25} rowsPerPageOptions={[25]} onPageChange={(_, p) => setPage(p)} />
          </>
        )}
      </Card>
      {edit && <EmployeeDialog employee={edit === 'new' ? null : edit} onClose={(saved, sendNow) => {
        setEdit(null)
        if (params.get('yeni')) setParams({})
        if (saved) { reload(); if (sendNow) setSend(saved) }
      }} />}
      {bulk && <BulkSendDialog employees={selectedList} onClose={(sent) => { setBulk(false); if (sent) { setSelected({}); reload() } }} />}
      {importing && <ImportDialog onClose={(n) => { setImporting(false); if (n !== undefined) { notify(`${n} personel eklendi`); reload() } }} />}
      {files && <EmployeeFilesDialog employee={files} onClose={() => setFiles(null)} />}
      {send && <SendDialog employee={send} onClose={(created) => { setSend(null); if (created) reload() }} />}
    </>
  )
}

function EmployeeDialog({ employee, onClose }: { employee: Employee | null; onClose: (saved?: Employee, sendNow?: boolean) => void }) {
  const notify = useNotify()
  const [f, setF] = useState({
    firstName: employee?.firstName ?? '', lastName: employee?.lastName ?? '', nationalId: '', phone: employee?.phoneDisplay ?? '', email: employee?.email ?? '',
    position: employee?.position ?? '', department: employee?.department ?? '', startDate: employee?.startDate ?? '',
  })
  const [errors, setErrors] = useState<Record<string, string[]>>({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement>) => setF({ ...f, [k]: e.target.value })
  const save = async (sendNow: boolean) => {
    setBusy(true); setError(''); setErrors({})
    try {
      const body = { ...f, startDate: f.startDate || null, nationalId: f.nationalId || null }
      const saved = employee ? await api.put<Employee>(`/employees/${employee.id}`, body) : await api.post<Employee>('/employees', body)
      notify(employee ? 'Personel güncellendi' : 'Personel eklendi')
      onClose(saved, sendNow)
    } catch (e) {
      setError(errText(e))
      if (e instanceof ApiError && e.errors) setErrors(e.errors)
    } finally { setBusy(false) }
  }
  const archive = async () => {
    if (!employee) return
    await api.post(`/employees/${employee.id}/${employee.isArchived ? 'restore' : 'archive'}`)
    notify(employee.isArchived ? 'Arşivden çıkarıldı' : 'Arşive alındı')
    onClose(employee)
  }
  return (
    <Dialog open onClose={() => onClose()} fullWidth maxWidth="sm">
      <DialogTitle>{employee ? 'Personeli düzenle' : 'Yeni personel'}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField id="e-first" label="Ad" required value={f.firstName} onChange={set('firstName')} />
            <TextField id="e-last" label="Soyad" required value={f.lastName} onChange={set('lastName')} />
          </Stack>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField id="e-phone" label="Cep telefonu" required value={f.phone} onChange={set('phone')} helperText="Link ve kodlar bu numaraya gider" inputMode="tel" />
            <TextField id="e-email" label="E-posta" type="email" value={f.email} onChange={set('email')} helperText="Onaylı kopya için (isteğe bağlı)" />
          </Stack>
          <TextField id="e-tc" label="T.C. kimlik no" value={f.nationalId} onChange={(e) => setF({ ...f, nationalId: e.target.value.replace(/\D/g, '').slice(0, 11) })}
            error={!!errors.nationalId} helperText={employee ? `Kayıtlı: ${employee.nationalIdMasked}. Değiştirmek için yeni numarayı girin.` : 'Mobil imza / e-imza eşleşmesi için gerekli. Şifreli saklanır.'}
            slotProps={{ htmlInput: { inputMode: 'numeric', autoComplete: 'off' } }} />
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField id="e-pos" label="Görevi" value={f.position} onChange={set('position')} />
            <TextField id="e-dep" label="Departmanı" value={f.department} onChange={set('department')} />
          </Stack>
          <TextField id="e-start" label="İşe başlama tarihi" type="date" value={f.startDate} onChange={set('startDate')} slotProps={{ inputLabel: { shrink: true } }} />
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2, flexWrap: 'wrap', gap: 1 }}>
        {employee && <Button color="inherit" onClick={archive} sx={{ mr: 'auto' }}>{employee.isArchived ? 'Arşivden çıkar' : 'Arşive al'}</Button>}
        <Button onClick={() => onClose()}>Vazgeç</Button>
        <Button variant="outlined" onClick={() => save(false)} disabled={busy}>Kaydet</Button>
        {!employee && <Button variant="contained" color="secondary" onClick={() => save(true)} disabled={busy}>Kaydet ve evrak gönder</Button>}
      </DialogActions>
    </Dialog>
  )
}

export function SendDialog({ employee, onClose }: { employee: Employee; onClose: (created?: boolean) => void }) {
  const notify = useNotify()
  const nav = useNavigate()
  const packages = useLoad(() => api.get<Package[]>('/packages'))
  const active = packages.data?.filter((p) => p.isActive) ?? []
  const [packageId, setPackageId] = useState('')
  const setup = useLoad(() => api.get<SetupStatus>('/setup-status'))
  const smsOn = !!setup.data?.smsEnabled
  const [sms, setSms] = useState(true)
  const [email, setEmail] = useState(!!employee.email)
  const [result, setResult] = useState<CreatedProcess | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  useEffect(() => { if (!packageId && active.length) setPackageId((active.find((p) => p.isDefault) ?? active[0]).id) }, [active, packageId])
  const pkg = active.find((p) => p.id === packageId)

  const submit = async () => {
    setBusy(true); setError('')
    try {
      const r = await api.post<CreatedProcess>('/processes', { employeeId: employee.id, packageId, sendSms: sms, sendEmail: email })
      setResult(r)
      notify(r.sms ? `Evraklar ${r.sms.channel === 'Email' ? 'e-posta' : 'SMS'} ile gönderildi` : 'Süreç oluşturuldu')
    } catch (e) { setError(errText(e)) } finally { setBusy(false) }
  }
  const copy = async () => {
    try { await navigator.clipboard.writeText(result!.link); notify('Link kopyalandı') } catch { notify('Kopyalanamadı; linki seçip kopyalayın', 'error') }
  }

  return (
    <Dialog open onClose={() => onClose(!!result)} fullWidth maxWidth="sm">
      <DialogTitle>{result ? 'Evraklar gönderildi' : `${employee.fullName} için evrak gönder`}</DialogTitle>
      <DialogContent>
        {result ? (
          <Stack spacing={2} sx={{ pt: 1 }}>
            {result.sms ? <Alert severity={result.sms.status === 'Failed' ? 'error' : 'success'}>
              {(result.sms.channel === 'Email' ? 'E-posta' : 'SMS') + (result.sms.status === 'Simulated' ? ' simüle edildi (demo ortamı). ' : result.sms.status === 'Failed' ? ` gönderilemedi: ${result.sms.error}. ` : ' gönderildi. ')}
              {result.sms.to}
            </Alert> : <Alert severity="warning">Mesaj gönderilemedi (e-posta ayarı yapılmamış olabilir). Linki aşağıdan kopyalayıp personele iletebilirsiniz.</Alert>}
            <Typography variant="body2" color="text.secondary">Kişiye özel link. Güvenlik gereği yalnız şimdi gösterilir; sonradan gerekirse yeni link üretirsiniz.</Typography>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ bgcolor: 'background.default', p: 1.5, borderRadius: 1 }}>
              <Typography sx={{ fontFamily: 'monospace', fontSize: 13, wordBreak: 'break-all', flex: 1 }}>{result.link}</Typography>
              <IconButton onClick={copy} aria-label="Linki kopyala"><ContentCopyIcon /></IconButton>
            </Stack>
          </Stack>
        ) : (
          <Stack spacing={2} sx={{ pt: 1 }}>
            {packages.data && active.length === 0 && <Alert severity="warning">Etkin evrak seti yok. Önce Evrak setleri sayfasından bir set oluşturun.</Alert>}
            <TextField id="s-pkg" select label="Evrak seti" value={packageId} onChange={(e) => setPackageId(e.target.value)}>
              {active.map((p) => <MenuItem key={p.id} value={p.id}>{p.name} — {p.items.length} belge, {p.pageCount} sayfa</MenuItem>)}
            </TextField>
            {pkg && <Typography variant="body2" color="text.secondary">{pkg.items.map((i) => i.title).join(' · ')}</Typography>}
            {smsOn ? <>
              <FormControlLabel control={<Checkbox checked={sms} onChange={(e) => setSms(e.target.checked)} />} label={`SMS ile gönder (${employee.phoneDisplay})`} />
              <FormControlLabel disabled={!employee.email} control={<Checkbox checked={email} onChange={(e) => setEmail(e.target.checked)} />} label={employee.email ? `E-posta ile de gönder (${employee.email})` : 'E-posta kayıtlı değil'} />
            </> : employee.email
              ? <Alert severity="info">Link ve giriş kodu <b>{employee.email}</b> adresine e-postayla gönderilecek. (SMS gönderimi kapalı.)</Alert>
              : <Alert severity="warning">Bu personelin e-posta adresi yok. SMS kapalı olduğu için önce personeli düzenleyip e-posta adresini ekleyin.</Alert>}
            {error && <Alert severity="error">{error}</Alert>}
          </Stack>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        {result ? (
          <>
            <Button onClick={() => onClose(true)}>Kapat</Button>
            <Button variant="contained" onClick={() => nav(`/panel/surecler/${result.id}`)}>Süreci aç</Button>
          </>
        ) : (
          <>
            <Button onClick={() => onClose()}>Vazgeç</Button>
            <Button variant="contained" color="secondary" onClick={submit} disabled={busy || !packageId}>{busy ? 'Gönderiliyor…' : 'Gönder'}</Button>
          </>
        )}
      </DialogActions>
    </Dialog>
  )
}
