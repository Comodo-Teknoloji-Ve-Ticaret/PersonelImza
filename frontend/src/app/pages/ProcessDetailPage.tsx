import { Accordion, AccordionDetails, AccordionSummary, Alert, Box, Button, Card, CardContent, Chip, Dialog, DialogActions, DialogContent, DialogTitle, IconButton, Stack, Step, StepLabel, Stepper, TextField, Typography } from '@mui/material'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import { useEffect, useRef, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, download, saveBlob } from '../../api/client'
import type { CreatedProcess, FileItem, ProcessDetail, ProcessDoc, SetupStatus, SignRequestStatus } from '../../api/types'
import { SignaturePad } from '../../sign/SignaturePad'
import { colors } from '../../theme'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { ConfirmButton, docStatusLabel, dt, errText, MethodChip, methodLabel, PageHeader, StatusChip, useLoad, useNotify } from '../components/ui'

const fileLabel: Record<FileItem['kind'], string> = { Dossier: 'Onaylı dosya', DocumentPdf: 'Personele gönderilen PDF', WetPhoto: 'Fotoğraf', WetScanPdf: 'Islak imzalı PDF' }

export default function ProcessDetailPage() {
  const { id } = useParams()
  const { can, user } = useAuth()
  const write = can('Owner', 'HrManager')
  const notify = useNotify()
  const { data: p, error, reload, setData } = useLoad(() => api.get<ProcessDetail>(`/processes/${id}`), [id])
  const setup = useLoad(() => api.get<SetupStatus>('/setup-status'))
  const [link, setLink] = useState<CreatedProcess | null>(null)
  const [countersign, setCountersign] = useState<ProcessDoc | null>(null)
  const [countersignAll, setCountersignAll] = useState<ProcessDoc[]>([])
  const [wet, setWet] = useState<ProcessDoc | null>(null)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!p) return <Loading />

  const open = p.status !== 'Completed' && p.status !== 'Cancelled'
  const steps: [string, string | null][] = [
    ['Gönderildi', p.createdAt], ['Link açıldı', p.openedAt], ['Kodla doğrulandı', p.verifiedAt], ['Personel tamamladı', p.employeeCompletedAt], ['Süreç tamamlandı', p.completedAt],
  ]
  const active = steps.findIndex(([, at]) => !at)
  const renew = async () => {
    try { setLink(await api.post<CreatedProcess>(`/processes/${p.id}/renew?sms=true`)); reload() } catch (e) { notify(errText(e), 'error') }
  }

  return (
    <>
      <PageHeader title={p.employee.fullName} subtitle={`${p.packageName} · ${p.documents.length} belge, ${p.documents.reduce((a, x) => a + x.pageCount, 0)} sayfa`}
        actions={<>
          <StatusChip status={p.status} expired={p.isExpired} locked={p.isLocked} />
          <Button variant="outlined" onClick={() => download(`/processes/${p.id}/pdf`, `ise-giris-${p.employee.lastName.toLowerCase()}.pdf`).catch((e) => notify(errText(e), 'error'))}>
            {p.hasPdf ? 'Onaylı PDF' : 'Taslak PDF'}
          </Button>
          {write && open && p.status !== 'AwaitingEmployer' && <Button variant="contained" color="secondary" onClick={renew}>Yeni link gönder</Button>}
        </>} />

      {p.isLocked && <Alert severity="error" sx={{ mb: 2 }}>Çok fazla hatalı kod denemesi nedeniyle link kilitlendi. Personelle konuşup yeni link gönderin.</Alert>}
      {p.isExpired && open && <Alert severity="warning" sx={{ mb: 2 }}>Linkin süresi doldu ({dt(p.expiresAt)}). Yeni link gönderebilirsiniz.</Alert>}
      {p.status === 'AwaitingEmployer' && (() => {
        const pending = p.documents.filter((x) => x.requiresEmployerSignature && !x.employerSignedAt && x.employeeSignedAt && (x.method === 'Approval' || x.method === 'SmsOtp'))
        return <Alert severity="info" sx={{ mb: 2 }} action={pending.length > 1 && user?.canCountersign
          ? <Button color="inherit" variant="outlined" size="small" onClick={() => { setCountersignAll(pending.slice(1)); setCountersign(pending[0]) }}>{pending.length} belgeyi tek seferde imzala</Button> : undefined}>
          Personel kendi tarafını tamamladı. Aşağıda işveren imzası bekleyen belgeleri imzalayın.
        </Alert>
      })()}
      {p.status === 'Rejected' && <Alert severity="error" sx={{ mb: 2 }}>Personel bazı belgeleri onaylamadı. Gerekçesi aşağıda ilgili belgede. Personelle görüşün; belge metnini düzeltip yeniden göndermek için süreci iptal edip yeni gönderim yapabilirsiniz.</Alert>}
      {p.status === 'Cancelled' && <Alert severity="info" sx={{ mb: 2 }}>Süreç {dt(p.cancelledAt)} tarihinde iptal edildi. {p.cancelReason}</Alert>}

      <Card sx={{ mb: 3 }}>
        <CardContent sx={{ overflowX: 'auto' }}>
          <Stepper activeStep={active < 0 ? steps.length : active} alternativeLabel sx={{ minWidth: 560 }}>
            {steps.map(([l, at]) => <Step key={l} completed={!!at}><StepLabel optional={<Typography variant="caption">{at ? dt(at) : ''}</Typography>}>{l}</StepLabel></Step>)}
          </Stepper>
        </CardContent>
      </Card>

      <Typography variant="h6" component="h2" sx={{ mb: 1.5 }}>Belgeler ve delil kaydı</Typography>
      <Box sx={{ mb: 3 }}>
        {p.documents.map((doc) => (
          <Accordion key={doc.id} disableGutters sx={{ border: `1px solid ${colors.line}`, '&:not(:last-child)': { borderBottom: 0 }, '&:before': { display: 'none' } }} elevation={0}>
            <AccordionSummary expandIcon={<ExpandMoreIcon />}>
              <Stack direction={{ xs: 'column', md: 'row' }} spacing={1.5} alignItems={{ md: 'center' }} sx={{ width: '100%', pr: 1 }}>
                <Typography sx={{ fontFamily: 'monospace', fontSize: 13, color: 'text.secondary', minWidth: 60 }}>{doc.code}</Typography>
                <Typography sx={{ fontWeight: 500, flex: 1 }}>{doc.title}<Typography component="span" variant="caption" color="text.secondary"> · sürüm {doc.versionNo} · {doc.pageCount} sayfa</Typography></Typography>
                <MethodChip method={doc.method} />
                <Chip size="small" label={doc.status === 'Pending' && doc.employeeSignedAt ? 'Islak imza bekliyor' : docStatusLabel[doc.status]}
                  color={doc.status === 'Completed' ? 'success' : doc.status === 'AwaitingEmployer' || doc.status === 'Rejected' ? 'error' : 'default'} variant={doc.status === 'Completed' ? 'filled' : 'outlined'} />
              </Stack>
            </AccordionSummary>
            <AccordionDetails>
              <Stack spacing={1.5}>
                {doc.rejectReason && <Alert severity="error">Personel onaylamadı ({dt(doc.rejectedAt)}): “{doc.rejectReason}”</Alert>}
                <Typography variant="caption" sx={{ fontFamily: 'monospace', color: 'text.secondary', wordBreak: 'break-all' }}>Belge özeti (SHA-256): {doc.contentHash}</Typography>
                {doc.evidences.length === 0 && <Typography variant="body2" color="text.secondary">Henüz onay yok.</Typography>}
                {doc.evidences.map((e) => (
                  <Box key={e.id} sx={{ bgcolor: colors.ground, borderRadius: 1.5, p: 1.5 }}>
                    <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap" useFlexGap>
                      <Typography sx={{ fontWeight: 600 }}>{e.signerRole === 'Employee' ? 'Personel' : 'İşveren'}: {e.signerName}</Typography>
                      <Chip size="small" label={e.statement.startsWith('El yazısı imzasını') ? 'Çizilen el imzası' : methodLabel[e.method]} />
                      {e.isSimulated && <Chip size="small" color="warning" label="Simülasyon — hukuki geçerliliği yok" />}
                      {e.isRejection && <Chip size="small" color="error" label="Onaylamadı" />}
                    </Stack>
                    <Typography variant="body2" sx={{ mt: 0.5 }}>{dt(e.createdAt)} · IP {e.ip ?? '—'}{e.readSeconds != null ? ` · okuma ${e.readSeconds} sn` : ''}{e.scrolledToEnd ? ' · sonuna kadar okundu' : ''}</Typography>
                    <Typography variant="caption" color="text.secondary" display="block">{e.statement}</Typography>
                    {e.certificateSubject && <Typography variant="caption" color="text.secondary" display="block" sx={{ wordBreak: 'break-all' }}>Sertifika: {e.certificateSubject} · seri {e.certificateSerial} · {e.certificateIssuer}</Typography>}
                    {e.provider && <Typography variant="caption" color="text.secondary" display="block">Sağlayıcı: {e.provider}{e.providerTransactionId ? ` · işlem ${e.providerTransactionId}` : ''}</Typography>}
                    {e.userAgent && <Typography variant="caption" color="text.secondary" display="block" sx={{ wordBreak: 'break-all' }}>{e.userAgent}</Typography>}
                  </Box>
                ))}
                {doc.wetSignatureNote && <Alert severity="success">Islak imza teslim alındı: {doc.wetSignatureNote}</Alert>}
                {doc.files.length > 0 && (
                  <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
                    {doc.files.map((f) => (
                      <Button key={f.id} size="small" variant="outlined" onClick={() => download(`/processes/${p.id}/files/${f.id}`, f.fileName).catch((e) => notify(errText(e), 'error'))}>
                        {fileLabel[f.kind]}{f.kind === 'WetPhoto' ? ` ${doc.files.filter((x) => x.kind === 'WetPhoto').indexOf(f) + 1}` : ''} · {f.size < 1024 * 1024 ? `${Math.max(1, Math.round(f.size / 1024))} KB` : `${(f.size / 1024 / 1024).toFixed(1)} MB`}
                      </Button>
                    ))}
                  </Stack>
                )}
                {write && p.status !== 'Cancelled' && (
                  <Stack direction="row" spacing={1}>
                    {doc.requiresEmployerSignature && !doc.employerSignedAt && doc.method !== 'WetSignature' && (
                      <Button variant="contained" color="error" disabled={!user?.canCountersign || !doc.employeeSignedAt} onClick={() => setCountersign(doc)}>
                        İşveren adına imzala
                      </Button>
                    )}
                    {doc.method === 'WetSignature' && doc.status !== 'Completed' && <Button variant="outlined" onClick={() => setWet(doc)}>Islak imzalı kâğıdın fotoğrafını yükle</Button>}
                  </Stack>
                )}
                {doc.requiresEmployerSignature && !doc.employerSignedAt && write && !user?.canCountersign && <Typography variant="caption" color="text.secondary">İşveren adına imza yetkiniz yok. Şirket sahibi Kullanıcılar sayfasından yetki verebilir.</Typography>}
              </Stack>
            </AccordionDetails>
          </Accordion>
        ))}
      </Box>

      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
        <Card>
          <CardContent>
            <Typography variant="h6" component="h2">Personel</Typography>
            {p.handSignatureFileId && <HandSignature processId={p.id} fileId={p.handSignatureFileId} />}
            {p.employerSignatureFileId && <HandSignature processId={p.id} fileId={p.employerSignatureFileId} label="İşveren yetkilisinin imzası" />}
            {!!p.uploads?.length && (
              <Box sx={{ my: 1.5 }}>
                <Typography variant="caption" color="text.secondary">Personelin yüklediği belgeler</Typography>
                <Stack spacing={0.75} sx={{ mt: 0.5 }}>
                  {p.uploads.map((u) => (
                    <Stack key={u.key} direction="row" spacing={1} alignItems="center">
                      <Typography variant="body2" sx={{ flex: 1 }}>{u.label}</Typography>
                      {u.fileId
                        ? <Button size="small" variant="outlined" onClick={() => download(`/processes/${p.id}/files/${u.fileId}`, u.fileName ?? u.key).catch((e) => notify(errText(e), 'error'))}>
                            İndir ({u.contentType === 'application/pdf' ? 'PDF' : 'fotoğraf'})
                          </Button>
                        : <Typography variant="caption" color="text.secondary">Yüklenmedi</Typography>}
                    </Stack>
                  ))}
                </Stack>
              </Box>
            )}
            <Stack spacing={0.5} sx={{ mt: 1 }}>
              <Typography variant="body2">Telefon: {p.employee.phoneDisplay}</Typography>
              <Typography variant="body2">T.C. kimlik: {p.employee.nationalIdMasked}</Typography>
              <Typography variant="body2">Görev: {p.employee.position ?? '—'} · {p.employee.department ?? '—'}</Typography>
              <Typography variant="body2">Link geçerliliği: {dt(p.expiresAt)} · {p.reminderCount} kez yenilendi</Typography>
            </Stack>
            {write && open && (
              <Box sx={{ mt: 2 }}>
                <ConfirmButton label="Süreci iptal et" confirm="Link geçersiz olacak. Emin misiniz?" onConfirm={async () => {
                  await api.post(`/processes/${p.id}/cancel`, { reason: 'Panelden iptal edildi' }); notify('Süreç iptal edildi'); reload()
                }} />
              </Box>
            )}
          </CardContent>
        </Card>
        <Card>
          <CardContent>
            <Typography variant="h6" component="h2">Giden mesajlar</Typography>
            <Stack spacing={1} sx={{ mt: 1 }}>
              {p.messages.length === 0 && <Typography variant="body2" color="text.secondary">Mesaj yok.</Typography>}
              {p.messages.map((m) => (
                <Box key={m.id} sx={{ borderBottom: `1px solid ${colors.line}`, pb: 1 }}>
                  <Typography variant="caption" color="text.secondary">{dt(m.createdAt)} · {m.channel === 'Sms' ? 'SMS' : 'E-posta'} · {m.to} · {m.status === 'Simulated' ? 'simülasyon' : m.status === 'Sent' ? 'gönderildi' : 'başarısız'}</Typography>
                  <Typography variant="body2">{m.subject ? <b>{m.subject}: </b> : null}{m.body.length > 180 ? m.body.slice(0, 180) + '…' : m.body}</Typography>
                  {m.error && <Typography variant="caption" color="error">{m.error}</Typography>}
                </Box>
              ))}
            </Stack>
          </CardContent>
        </Card>
      </Box>

      {link && <LinkDialog link={link} onClose={() => setLink(null)} />}
      {countersign && <CountersignDialog processId={p.id} doc={countersign} more={countersignAll} hasSignature={!!p.employerSignatureFileId} simulation={!!setup.data?.simulationAllowed}
        onClose={(updated) => { setCountersign(null); setCountersignAll([]); if (updated) { setData(updated); notify('İşveren imzası kaydedildi') } else reload() }} />}
      {wet && <WetDialog processId={p.id} doc={wet} onClose={(updated) => { setWet(null); if (updated) { setData(updated); notify('Islak imza işlendi') } }} />}
    </>
  )
}

/** Personelin telefonda çizdiği imza (yetkili istekle çekilip gösterilir). */
function HandSignature({ processId, fileId, label = 'Personelin çizdiği imza' }: { processId: string; fileId: string; label?: string }) {
  const [url, setUrl] = useState<string | null>(null)
  useEffect(() => {
    let u: string | null = null
    api.get<Blob>(`/processes/${processId}/files/${fileId}`).then((b) => { u = URL.createObjectURL(b); setUrl(u) }).catch(() => {})
    return () => { if (u) URL.revokeObjectURL(u) }
  }, [processId, fileId])
  return (
    <Box sx={{ my: 1.5 }}>
      <Typography variant="caption" color="text.secondary">{label}</Typography>
      <Box sx={{ border: `1px solid ${colors.line}`, borderRadius: 1, height: 90, display: 'grid', placeItems: 'center', bgcolor: '#fff', mt: 0.5 }}>
        {url && <Box component="img" src={url} alt={label} sx={{ maxHeight: 82, maxWidth: '100%' }} />}
      </Box>
    </Box>
  )
}

function LinkDialog({ link, onClose }: { link: CreatedProcess; onClose: () => void }) {
  const notify = useNotify()
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>Yeni link oluşturuldu</DialogTitle>
      <DialogContent>
        <Stack spacing={2}>
          <Alert severity={link.sms ? 'success' : 'warning'}>{link.sms ? `${link.sms.channel === 'Email' ? 'E-posta' : 'SMS'} ${link.sms.status === 'Simulated' ? 'simüle edildi' : link.sms.status === 'Failed' ? 'gönderilemedi' : 'gönderildi'}: ${link.sms.to}` : 'Mesaj gönderilemedi; linki personele iletin.'} Eski link artık çalışmaz.</Alert>
          <Stack direction="row" spacing={1} alignItems="center" sx={{ bgcolor: 'background.default', p: 1.5, borderRadius: 1 }}>
            <Typography sx={{ fontFamily: 'monospace', fontSize: 13, wordBreak: 'break-all', flex: 1 }}>{link.link}</Typography>
            <IconButton aria-label="Linki kopyala" onClick={async () => { try { await navigator.clipboard.writeText(link.link); notify('Kopyalandı') } catch { notify('Kopyalanamadı', 'error') } }}><ContentCopyIcon /></IconButton>
          </Stack>
        </Stack>
      </DialogContent>
      <DialogActions><Button onClick={onClose}>Kapat</Button></DialogActions>
    </Dialog>
  )
}

/** Telefon fotoğrafını düzeltir (EXIF yönü) ve en fazla 2400 piksele küçültür; sonuç JPEG. */
async function normalizePhoto(file: File): Promise<Blob> {
  try {
    const bmp = await createImageBitmap(file, { imageOrientation: 'from-image' })
    const scale = Math.min(1, 2400 / Math.max(bmp.width, bmp.height))
    const canvas = document.createElement('canvas')
    canvas.width = Math.round(bmp.width * scale)
    canvas.height = Math.round(bmp.height * scale)
    canvas.getContext('2d')!.drawImage(bmp, 0, 0, canvas.width, canvas.height)
    return await new Promise<Blob>((res, rej) => canvas.toBlob((b) => (b ? res(b) : rej(new Error('Fotoğraf işlenemedi'))), 'image/jpeg', 0.88))
  } catch {
    return file // tarayıcı çözemezse olduğu gibi gönderilir; sunucu JPEG/PNG değilse reddeder
  }
}

function WetDialog({ processId, doc, onClose }: { processId: string; doc: ProcessDoc; onClose: (p?: ProcessDetail) => void }) {
  const [note, setNote] = useState('İmzalı nüsha özlük dosyasına konuldu.')
  const [photos, setPhotos] = useState<{ blob: Blob; url: string }[]>([])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  useEffect(() => () => photos.forEach((p) => URL.revokeObjectURL(p.url)), [photos])
  const add = async (files: FileList | null) => {
    if (!files) return
    setBusy(true)
    const next = [...photos]
    for (const f of Array.from(files)) { const blob = await normalizePhoto(f); next.push({ blob, url: URL.createObjectURL(blob) }) }
    setPhotos(next.slice(0, 15)); setBusy(false)
  }
  const save = async () => {
    setBusy(true); setError('')
    try {
      const form = new FormData()
      form.append('note', note)
      photos.forEach((p, i) => form.append('files', p.blob, `sayfa-${i + 1}.jpg`))
      onClose(await api.post<ProcessDetail>(`/processes/${processId}/documents/${doc.id}/wet`, form))
    } catch (e) { setError(errText(e)) } finally { setBusy(false) }
  }
  return (
    <Dialog open onClose={() => onClose()} fullWidth maxWidth="sm">
      <DialogTitle>Islak imza: {doc.title}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Typography variant="body2" color="text.secondary">
            Personelin ıslak imzaladığı kâğıdın her sayfasının fotoğrafını çekin. Fotoğraflar olduğu gibi saklanır ve ayrıca tek PDF'e dönüştürülüp onaylı dosyaya eklenir.
          </Typography>
          <Stack direction="row" spacing={1}>
            <Button variant="contained" component="label" disabled={busy || photos.length >= 15}>Fotoğraf çek
              <input hidden type="file" accept="image/*" capture="environment" onChange={(e) => { void add(e.target.files); e.target.value = '' }} />
            </Button>
            <Button variant="outlined" component="label" disabled={busy || photos.length >= 15}>Galeriden seç
              <input hidden type="file" accept="image/jpeg,image/png,image/*" multiple onChange={(e) => { void add(e.target.files); e.target.value = '' }} />
            </Button>
          </Stack>
          {photos.length > 0 && (
            <Box sx={{ display: 'grid', gap: 1, gridTemplateColumns: 'repeat(auto-fill, minmax(96px, 1fr))' }}>
              {photos.map((p, i) => (
                <Box key={p.url} sx={{ position: 'relative', border: `1px solid ${colors.line}`, borderRadius: 1, overflow: 'hidden' }}>
                  <Box component="img" src={p.url} alt={`Sayfa ${i + 1}`} sx={{ width: '100%', height: 120, objectFit: 'cover', display: 'block' }} />
                  <Typography variant="caption" sx={{ position: 'absolute', left: 4, top: 2, bgcolor: 'rgba(255,255,255,.85)', px: 0.5, borderRadius: 0.5 }}>{i + 1}</Typography>
                  <Button size="small" color="error" onClick={() => setPhotos(photos.filter((_, j) => j !== i))} sx={{ position: 'absolute', right: 0, bottom: 0, minWidth: 0, bgcolor: 'rgba(255,255,255,.9)' }}>Sil</Button>
                </Box>
              ))}
            </Box>
          )}
          <TextField id="wet-note" label="Not" value={note} onChange={(e) => setNote(e.target.value)} multiline minRows={2} />
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={() => onClose()}>Vazgeç</Button>
        <Button variant="contained" onClick={save} disabled={busy || photos.length === 0}>{busy ? 'Yükleniyor…' : `Kaydet (${photos.length} fotoğraf)`}</Button>
      </DialogActions>
    </Dialog>
  )
}

/** İşveren karşı imzası: mobil imza (telefona onay), e-imza (imza dosyası yükleme) veya şifreyle onay. */
function CountersignDialog({ processId, doc, more = [], hasSignature, simulation, onClose }: { processId: string; doc: ProcessDoc; more?: ProcessDoc[]; hasSignature: boolean; simulation: boolean; onClose: (p?: ProcessDetail) => void }) {
  const [signature, setSignature] = useState<string | null>(null)
  const [redraw, setRedraw] = useState(!hasSignature)
  const base = `/processes/${processId}/documents/${doc.id}/countersign`
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [password, setPassword] = useState('')
  const [req, setReq] = useState<SignRequestStatus | null>(null)
  const timer = useRef<number>(0)
  useEffect(() => () => window.clearTimeout(timer.current), [])

  const poll = (r: SignRequestStatus) => {
    timer.current = window.setTimeout(async () => {
      try {
        const s = await api.get<SignRequestStatus>(`${base}/mobile/${r.requestId}`)
        setReq(s)
        if (s.status === 'Pending') poll(s)
        else if (s.status === 'Signed') onClose(await api.get<ProcessDetail>(`/processes/${processId}`))
      } catch (e) { setError(errText(e)) }
    }, 2000)
  }
  const run = async (fn: () => Promise<void>) => { setBusy(true); setError(''); try { await fn() } catch (e) { setError(errText(e)) } finally { setBusy(false) } }

  const mobile = () => run(async () => { const r = await api.post<SignRequestStatus>(`${base}/mobile`); setReq(r); if (r.status === 'Pending') poll(r) })
  const approve = () => run(async () => {
    // Toplu imza: ilk belgede çizilen imza kaydedilir, kalan belgeler aynı imza ve şifreyle onaylanır.
    let last = await api.post<ProcessDetail>(`${base}/approve`, { password, signature: redraw ? signature : null })
    for (const d of more) last = await api.post<ProcessDetail>(`/processes/${processId}/documents/${d.id}/countersign/approve`, { password })
    onClose(last)
  })
  const esignData = () => run(async () => {
    const r = await api.get<{ dataBase64: string; fileName: string }>(`${base}/esign`)
    saveBlob(new Blob([Uint8Array.from(atob(r.dataBase64), (c) => c.charCodeAt(0))], { type: 'text/plain' }), r.fileName)
  })
  const esignUpload = (file: File) => run(async () => {
    const buf = new Uint8Array(await file.arrayBuffer())
    const text = new TextDecoder().decode(buf).trim()
    const b64 = /^[A-Za-z0-9+/=\s]+$/.test(text) ? text.replace(/\s/g, '') : btoa(String.fromCharCode(...buf))
    onClose(await api.post<ProcessDetail>(`${base}/esign`, { signatureBase64: b64 }))
  })
  const esignSim = () => run(async () => onClose(await api.post<ProcessDetail>(`${base}/esign/simulate`)))

  return (
    <Dialog open onClose={() => onClose()} fullWidth maxWidth="sm">
      <DialogTitle>{more.length ? `İşveren adına imza: ${more.length + 1} belge` : `İşveren adına imza: ${doc.title}`}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {doc.method === 'MobileSignature' && (
            req ? (
              <Alert severity={req.status === 'Signed' ? 'success' : req.status === 'Pending' ? 'info' : 'error'}>
                {req.message}{req.isSimulation && req.status === 'Pending' ? ' (Simülasyon: birkaç saniye içinde otomatik onaylanır.)' : ''}
              </Alert>
            ) : <Typography variant="body2">Kayıtlı cep telefonunuza operatörünüz üzerinden mobil imza onayı gönderilecek. Telefonunuzdaki mesajı onaylayıp mobil imza şifrenizi girin.</Typography>
          )}
          {doc.method === 'ESignature' && (
            <>
              <Typography variant="body2">1. İmzalanacak belgeyi indirin. 2. E-imza yazılımınızla (akıllı kart / token) ayrık CAdES imzası oluşturun. 3. Oluşan .p7s dosyasını yükleyin.</Typography>
              <Stack direction="row" spacing={1}>
                <Button variant="outlined" onClick={esignData} disabled={busy}>Belgeyi indir</Button>
                <Button variant="contained" component="label" disabled={busy}>İmza dosyasını yükle<input hidden type="file" accept=".p7s,.p7m,.sig,.txt" onChange={(e) => e.target.files?.[0] && esignUpload(e.target.files[0])} /></Button>
              </Stack>
              {simulation && <Button color="warning" onClick={esignSim} disabled={busy}>Demo: e-imzayı simüle et</Button>}
            </>
          )}
          {(doc.method === 'Approval' || doc.method === 'SmsOtp') && (
            <>
              {redraw ? (
                <Box>
                  <Typography variant="body2" sx={{ mb: 1 }}>İmzanızı çizin. Bu imza tüm belgelerin her sayfasının sol altına basılır; bu süreçteki diğer belgelerde tekrar sormayız.</Typography>
                  <SignaturePad onChange={setSignature} />
                </Box>
              ) : (
                <Alert severity="success" action={<Button size="small" onClick={() => setRedraw(true)}>Yeniden çiz</Button>}>Daha önce çizdiğiniz imza kullanılacak.</Alert>
              )}
            </>
          )}
          {(doc.method === 'Approval' || doc.method === 'SmsOtp') && (
            <TextField id="cs-pw" label="Şifreniz" type="password" value={password} onChange={(e) => setPassword(e.target.value)} helperText="Onayınızı şifrenizle teyit edin" autoComplete="current-password" />
          )}
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={() => onClose()}>Kapat</Button>
        {doc.method === 'MobileSignature' && (!req || req.status !== 'Pending') && <Button variant="contained" color="error" onClick={mobile} disabled={busy}>Mobil imza ile imzala</Button>}
        {(doc.method === 'Approval' || doc.method === 'SmsOtp') && <Button variant="contained" onClick={approve} disabled={busy || !password || (redraw && !signature)}>İmzala</Button>}
      </DialogActions>
    </Dialog>
  )
}
