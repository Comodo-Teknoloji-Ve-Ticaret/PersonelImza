import { Alert, Box, Button, Checkbox, Chip, Container, FormControlLabel, LinearProgress, Stack, TextField, Typography } from '@mui/material'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import RadioButtonUncheckedIcon from '@mui/icons-material/RadioButtonUnchecked'
import CancelIcon from '@mui/icons-material/Cancel'
import { useCallback, useEffect, useRef, useState } from 'react'
import { useParams } from 'react-router-dom'
import { API_BASE, parseError, request, saveBlob } from '../api/client'
import type { EmployeeUpload, FormField, OtpSent, SignDoc, SignIntro, SignOverview, SignRequestStatus } from '../api/types'
import { DocumentPreview } from '../app/components/DocumentPreview'
import { PdfViewer } from '../app/components/PdfViewer'
import { SignaturePad } from './SignaturePad'
import { colors } from '../theme'

type View = 'intro' | 'code' | 'form' | 'list' | 'doc' | 'finish' | 'done'
const errText = (e: unknown) => (e instanceof Error ? e.message : 'Bir hata oluştu.')

/** Personelin SMS'teki linkten açtığı ekran. Telefona göre tasarlandı; uygulama veya hesap gerekmez. */
export default function SignPage() {
  const { token = '' } = useParams()
  const storeKey = `pi-sign:${token}`
  const [intro, setIntro] = useState<SignIntro | null>(null)
  const [fatal, setFatal] = useState('')
  const [session, setSession] = useState<string | null>(() => { try { return sessionStorage.getItem(storeKey) } catch { return null } })
  const [overview, setOverview] = useState<SignOverview | null>(null)
  const [view, setView] = useState<View>('intro')
  const [docId, setDocId] = useState<string | null>(null)
  const [otp, setOtp] = useState<OtpSent | null>(null)
  const [simulation, setSimulation] = useState(false)
  const [error, setError] = useState('')

  useEffect(() => {
    document.title = 'İşe giriş evraklarım'
    const m = document.createElement('meta'); m.name = 'robots'; m.content = 'noindex,nofollow'; document.head.appendChild(m)
    const r = document.createElement('meta'); r.name = 'referrer'; r.content = 'no-referrer'; document.head.appendChild(r)
    return () => { m.remove(); r.remove() }
  }, [])

  const call = useCallback(<T,>(method: string, path: string, body?: unknown) =>
    request<T>(method, `/sign/${token}${path}`, body, false, session ? { 'X-Sign-Session': session } : undefined), [token, session])

  const loadOverview = useCallback(async () => {
    try {
      const o = await call<SignOverview>('GET', '/documents')
      setOverview(o)
      setView(o.employeeCompletedAt ? 'done' : !o.formDone ? 'form' : o.canComplete ? 'finish' : 'list')
    } catch (e) {
      const status = (e as { status?: number }).status
      if (status === 401) { setSession(null); try { sessionStorage.removeItem(storeKey) } catch { /* yok say */ } setView('intro') }
      else setFatal(errText(e))
    }
  }, [call, storeKey])

  useEffect(() => {
    request<SignIntro>('GET', `/sign/${token}`, undefined, false).then(setIntro).catch((e) => setFatal(errText(e)))
  }, [token])
  // Oturum açılınca (kod doğrulandı ya da sayfa yenilendi) belge listesini yükle.
  useEffect(() => { if (session && !overview) loadOverview() }, [session]) // eslint-disable-line react-hooks/exhaustive-deps

  const sendCode = async () => {
    setError('')
    try { const r = await call<OtpSent>('POST', '/otp'); setOtp(r); setSimulation(!!r.devCode); setView('code') } catch (e) { setError(errText(e)) }
  }
  const verify = async (code: string) => {
    setError('')
    try {
      const r = await call<{ sessionToken: string }>('POST', '/verify', { code })
      try { sessionStorage.setItem(storeKey, r.sessionToken) } catch { /* yok say */ }
      setSession(r.sessionToken)
    } catch (e) { setError(errText(e)) }
  }

  if (fatal) return <Shell><Alert severity="error" sx={{ mt: 4 }}>{fatal}</Alert></Shell>
  if (!intro) return <Shell><LinearProgress color="secondary" sx={{ mt: 4 }} /></Shell>
  if (intro.isExpired || intro.isLocked || intro.status === 'Cancelled')
    return <Shell company={intro.companyName}><Alert severity="warning" sx={{ mt: 4 }}>
      {intro.status === 'Cancelled' ? 'Bu evrak süreci iptal edildi.' : intro.isLocked ? 'Çok fazla hatalı deneme nedeniyle link kilitlendi.' : 'Linkin süresi doldu.'} İnsan kaynakları biriminden yeni link isteyin.
    </Alert></Shell>

  const docs = overview?.documents ?? []
  const done = docs.filter((x) => x.employeeDone).length
  const progress = overview ? (overview.employeeCompletedAt ? 100 : (done / Math.max(docs.length, 1)) * 100) : 0

  return (
    <Shell company={intro.companyName} progress={session ? progress : undefined} counter={session && overview ? `${done}/${docs.length}` : undefined}>
      {simulation && otp?.devCode && view === 'code' && <Alert severity="info" sx={{ mt: 2 }}>Demo ortamı: {intro.byEmail ? 'e-posta' : 'SMS'} gönderilmedi. Kod: <b>{otp.devCode}</b></Alert>}

      {!session && view === 'intro' && (
        <Stack spacing={2.5} sx={{ pt: 4 }}>
          <Typography variant="h1" sx={{ fontSize: 28 }}>Merhaba {intro.employeeFirstName}</Typography>
          <Typography color="text.secondary">{intro.companyName} işe giriş evraklarınızı hazırladı. Belgeleri sırayla okuyup onaylamanız yeterli; çıktı veya ıslak imza gerekmez.</Typography>
          <Box sx={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 1.5 }}>
            <Stat n={intro.documentCount} t="belge" /><Stat n={intro.pageCount} t="sayfa" />
          </Box>
          <Typography variant="body2" color="text.secondary">Kimliğinizi doğrulamak için {intro.byEmail ? `${intro.phoneMasked} e-posta adresinize` : `${intro.phoneMasked} numaralı telefonunuza`} 6 haneli kod göndereceğiz.</Typography>
          {error && <Alert severity="error">{error}</Alert>}
          <Button variant="contained" color="secondary" size="large" onClick={sendCode}>Kod gönder</Button>
        </Stack>
      )}

      {!session && view === 'code' && <CodeForm title={intro.byEmail ? 'E-postanıza gelen kod' : 'Telefonunuza gelen kod'} sentTo={otp?.sentTo} onSubmit={verify} onResend={sendCode} error={error} />}

      {session && view === 'form' && overview && (
        <FormView fields={overview.form} uploads={overview.uploads ?? []} onUploaded={setOverview} call={call} onBack={overview.formDone ? () => setView('list') : undefined}
          onDone={(o) => { setOverview(o); setView('list'); window.scrollTo(0, 0) }} />
      )}

      {session && view === 'list' && overview && (
        <Stack spacing={2} sx={{ pt: 3 }}>
          <Typography variant="h1" sx={{ fontSize: 24 }}>Evraklarınız</Typography>
          <Typography color="text.secondary">{done === 0 ? 'İlk belgeden başlayın. Her belgeyi sonuna kadar okuyun.' : `${docs.length - done} belge kaldı.`}</Typography>
          {overview.status === 'Rejected' && <Alert severity="warning">Onaylamadığınız belge var. İnsan kaynakları gerekçenizi gördü ve sizinle iletişime geçecek.</Alert>}
          {overview.form.length > 0 && (
            <Stack direction="row" spacing={1.5} alignItems="center" sx={{ bgcolor: '#fff', border: `1px solid ${colors.line}`, borderRadius: 2, px: 2, py: 1.5 }}>
              <CheckCircleIcon sx={{ color: colors.seal }} />
              <Box sx={{ flex: 1 }}>
                <Typography sx={{ fontWeight: 500, fontSize: 15 }}>Bilgileriniz</Typography>
                <Typography variant="caption" color="text.secondary">{overview.form.length} alan dolduruldu{overview.uploads?.length ? ` · ${overview.uploads.length} belge yüklendi` : ''}{overview.formLocked ? ' · onaylandığı için kilitli' : ''}</Typography>
              </Box>
              {!overview.formLocked && <Button size="small" onClick={() => setView('form')}>Düzenle</Button>}
            </Stack>
          )}
          <Box sx={{ bgcolor: '#fff', border: `1px solid ${colors.line}`, borderRadius: 2 }}>
            {docs.map((x) => (
              <Stack key={x.id} direction="row" spacing={1.5} alignItems="center" onClick={() => { setDocId(x.id); setView('doc') }}
                sx={{ px: 2, py: 1.5, borderBottom: `1px solid ${colors.line}`, '&:last-child': { borderBottom: 0 }, cursor: 'pointer' }}>
                {x.employeeDone ? <CheckCircleIcon sx={{ color: colors.seal }} /> : x.status === 'Rejected' ? <CancelIcon sx={{ color: colors.legal }} /> : <RadioButtonUncheckedIcon sx={{ color: colors.line }} />}
                <Box sx={{ flex: 1, minWidth: 0 }}>
                  <Typography sx={{ fontWeight: 500, fontSize: 15 }}>{x.title}</Typography>
                  <Typography variant="caption" color={x.status === 'Rejected' ? 'error' : 'text.secondary'}>{x.status === 'Rejected' ? 'Onaylamadınız' : `${x.pageCount} sayfa · ${x.methodLabel}`}</Typography>
                </Box>
              </Stack>
            ))}
          </Box>
          <Button variant="contained" color="secondary" size="large" disabled={!docs.some((x) => !x.employeeDone && x.status !== 'Rejected')} onClick={() => { const next = docs.find((x) => !x.employeeDone && x.status !== 'Rejected'); if (next) { setDocId(next.id); setView('doc') } }}>
            {done === 0 ? 'Başla' : 'Devam et'}
          </Button>
        </Stack>
      )}

      {session && view === 'doc' && overview && docId && (
        <DocView key={docId} doc={docs.find((x) => x.id === docId)!} index={docs.findIndex((x) => x.id === docId)} total={docs.length} call={call} simulation={simulation}
          onBack={() => setView('list')}
          onDone={(o) => {
            setOverview(o)
            const next = o.documents.find((x) => !x.employeeDone && x.status !== 'Rejected')
            if (next) setDocId(next.id)
            else if (o.documents.some((x) => x.status === 'Rejected')) setView('list')
            else setView('finish')
            window.scrollTo(0, 0)
          }} />
      )}

      {session && view === 'finish' && overview && (
        <Finish overview={overview} call={call} simulation={simulation} onDone={(o) => { setOverview(o); setView('done') }} onBack={() => setView('list')} />
      )}

      {session && view === 'done' && overview && (
        <Stack spacing={2} alignItems="center" sx={{ pt: 6, textAlign: 'center' }}>
          <Box sx={{ width: 84, height: 84, borderRadius: '50%', border: `3px solid ${colors.seal}`, color: colors.seal, display: 'grid', placeItems: 'center', fontSize: 40 }} aria-hidden>✓</Box>
          <Typography variant="h1" sx={{ fontSize: 26 }}>Evraklarınız tamamlandı</Typography>
          <Typography color="text.secondary">
            {overview.status === 'Completed'
              ? 'Tüm belgeler onaylandı. Onaylı kopyanızı aşağıdan indirebilirsiniz; e-posta adresiniz kayıtlıysa size de gönderildi.'
              : 'Sizin tarafınız tamamlandı. İşveren imzası tamamlanınca onaylı kopyanız bu linkten indirilebilir olacak.'}
          </Typography>
          {overview.hasPdf && <Button variant="contained" size="large" onClick={async () => {
            const res = await fetch(`${API_BASE}/api/sign/${token}/pdf`, { headers: { 'X-Sign-Session': session } })
            if (!res.ok) { setError((await parseError(res)).message); return }
            saveBlob(await res.blob(), 'ise-giris-evraklarim.pdf')
          }}>Onaylı kopyamı indir (PDF)</Button>}
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      )}
    </Shell>
  )
}

type Call = <T>(method: string, path: string, body?: unknown) => Promise<T>

/** Belgelerdeki boşluklar: her bilgi bir kez sorulur, geçtiği tüm belgelere yazılır. */
function FormView({ fields, uploads, onUploaded, call, onDone, onBack }: {
  fields: FormField[]; uploads: EmployeeUpload[]; onUploaded: (o: SignOverview) => void; call: Call; onDone: (o: SignOverview) => void; onBack?: () => void
}) {
  const today = new Date().toLocaleDateString('tr-TR', { day: '2-digit', month: '2-digit', year: 'numeric' })
  const [values, setValues] = useState<Record<string, string>>(() => Object.fromEntries(fields.map((f) => [f.label, f.value ?? (f.isDate ? today : '')])))
  // Tarih alanları gg.aa.yyyy saklanır; telefonda tarih seçici (yyyy-aa-gg) ile girilir.
  const toIso = (v: string) => { const m = v.match(/^(\d{2})\.(\d{2})\.(\d{4})$/); return m ? `${m[3]}-${m[2]}-${m[1]}` : '' }
  const fromIso = (v: string) => { const m = v.match(/^(\d{4})-(\d{2})-(\d{2})$/); return m ? `${m[3]}.${m[2]}.${m[1]}` : '' }
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [touched, setTouched] = useState(false)
  const empty = fields.filter((f) => !values[f.label]?.trim())
  const missing = uploads.filter((u) => !u.fileId)
  const save = async () => {
    setTouched(true)
    if (empty.length) { setError('Lütfen tüm alanları doldurun.'); return }
    if (missing.length) { setError('Lütfen istenen belgelerin hepsini yükleyin: ' + missing.map((u) => u.label).join(', ')); return }
    setBusy(true); setError('')
    try { onDone(await call<SignOverview>('POST', '/form', { values })) } catch (e) { setError(errText(e)) } finally { setBusy(false) }
  }
  return (
    <Stack spacing={2} sx={{ pt: 3, pb: 4 }}>
      <Typography variant="h1" sx={{ fontSize: 24 }}>Önce bilgilerinizi doldurun</Typography>
      <Typography color="text.secondary">Bu bilgiler sözleşmelerdeki boş yerlere yazılacak. Her bilgiyi bir kez girmeniz yeterli; geçtiği bütün belgelere otomatik eklenir.</Typography>
      <Stack spacing={2} sx={{ bgcolor: '#fff', border: `1px solid ${colors.line}`, borderRadius: 2, p: 2 }}>
        {fields.map((f) => f.isDate ? (
          <TextField key={f.label} id={`f-${f.label}`} label={f.label} type="date" value={toIso(values[f.label] ?? '')} required fullWidth
            error={touched && !values[f.label]?.trim()} slotProps={{ inputLabel: { shrink: true } }}
            helperText={f.documents.length > 1 ? `${f.documents.length} belgede geçiyor` : f.documents[0]}
            onChange={(e) => setValues((v) => ({ ...v, [f.label]: fromIso(e.target.value) }))} />
        ) : (
          <TextField key={f.label} id={`f-${f.label}`} label={f.label} value={values[f.label] ?? ''} required fullWidth
            multiline={f.multiline} minRows={f.multiline ? 2 : undefined}
            error={touched && !values[f.label]?.trim()}
            helperText={f.documents.length > 1 ? `${f.documents.length} belgede geçiyor` : f.documents[0]}
            slotProps={{ htmlInput: { maxLength: f.multiline ? 1000 : 300 } }}
            onChange={(e) => setValues((v) => ({ ...v, [f.label]: e.target.value }))} />
        ))}
      </Stack>
      {uploads.length > 0 && (
        <>
          <Typography variant="h2" sx={{ fontSize: 18, pt: 1 }}>İstenen belgeler</Typography>
          <Typography color="text.secondary" variant="body2">Her belgenin fotoğrafını çekin ya da PDF'ini seçin. Hepsi yüklenmeden devam edemezsiniz.</Typography>
          <Box sx={{ bgcolor: '#fff', border: `1px solid ${colors.line}`, borderRadius: 2 }}>
            {uploads.map((u) => <UploadRow key={u.key} item={u} call={call} onUploaded={(o) => { setError(''); onUploaded(o) }} error={touched && !u.fileId} />)}
          </Box>
        </>
      )}
      {error && <Alert severity="error">{error}</Alert>}
      <Button variant="contained" color="secondary" size="large" onClick={save} disabled={busy}>{busy ? 'Kaydediliyor…' : 'Kaydet ve belgelere geç'}</Button>
      {onBack && <Button onClick={onBack}>Vazgeç</Button>}
    </Stack>
  )
}

function UploadRow({ item, call, onUploaded, error }: { item: EmployeeUpload; call: Call; onUploaded: (o: SignOverview) => void; error: boolean }) {
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState('')
  const input = useRef<HTMLInputElement>(null)
  const pick = async (file: File | undefined) => {
    if (!file) return
    if (file.size > 10 * 1024 * 1024) { setErr('Dosya en fazla 10 MB olabilir.'); return }
    setBusy(true); setErr('')
    const fd = new FormData(); fd.append('file', file)
    try { onUploaded(await call<SignOverview>('POST', `/uploads/${item.key}`, fd)) } catch (e) { setErr(errText(e)) } finally { setBusy(false); if (input.current) input.current.value = '' }
  }
  const done = !!item.fileId
  return (
    <Stack direction="row" spacing={1.5} alignItems="center" sx={{ px: 2, py: 1.5, borderBottom: `1px solid ${colors.line}`, '&:last-child': { borderBottom: 0 } }}>
      {done ? <CheckCircleIcon sx={{ color: colors.seal }} /> : <RadioButtonUncheckedIcon sx={{ color: error ? 'error.main' : colors.line }} />}
      <Box sx={{ flex: 1, minWidth: 0 }}>
        <Typography sx={{ fontWeight: 500, fontSize: 15 }}>{item.label}</Typography>
        <Typography variant="caption" color={err || (error && !done) ? 'error' : 'text.secondary'}>
          {err || (busy ? 'Yükleniyor…' : done ? `Yüklendi · ${item.contentType === 'application/pdf' ? 'PDF' : 'fotoğraf'} · ${Math.max(1, Math.round(item.size / 1024))} KB` : 'Yüklenmedi')}
        </Typography>
      </Box>
      <input ref={input} type="file" accept="image/*,application/pdf" hidden onChange={(e) => pick(e.target.files?.[0])} />
      <Button size="small" variant={done ? 'text' : 'outlined'} disabled={busy} onClick={() => input.current?.click()}>{done ? 'Değiştir' : 'Yükle'}</Button>
    </Stack>
  )
}

function DocView({ doc, index, total, call, simulation, onBack, onDone }: {
  doc: SignDoc; index: number; total: number; call: Call; simulation: boolean; onBack: () => void; onDone: (o: SignOverview) => void
}) {
  const [read, setRead] = useState(doc.employeeDone)
  // PDF'te sayfalar çizilmeden "sonu" ekranda görünür; okuma kontrolü sayfalar çizildikten sonra başlar.
  const [ready, setReady] = useState(doc.source !== 'Pdf')
  const [agree, setAgree] = useState(false)
  const [code, setCode] = useState('')
  const [otp, setOtp] = useState<OtpSent | null>(null)
  const [req, setReq] = useState<SignRequestStatus | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [rejecting, setRejecting] = useState(false)
  const [reason, setReason] = useState('')
  const started = useRef(Date.now())
  const end = useRef<HTMLDivElement>(null)
  const timer = useRef<number>(0)
  useEffect(() => () => window.clearTimeout(timer.current), [])

  // Metnin sonu ekrana girince "okundu" sayılır.
  useEffect(() => {
    if (!end.current || read || !ready) return
    const io = new IntersectionObserver((es) => { if (es.some((e) => e.isIntersecting)) setRead(true) }, { threshold: 1 })
    io.observe(end.current)
    return () => io.disconnect()
  }, [read, ready])

  const seconds = () => Math.round((Date.now() - started.current) / 1000)
  const run = async (fn: () => Promise<void>) => { setBusy(true); setError(''); try { await fn() } catch (e) { setError(errText(e)) } finally { setBusy(false) } }
  const reject = () => run(async () => { onDone(await call<SignOverview>('POST', `/documents/${doc.id}/reject`, { reason })); setRejecting(false) })
  const approve = () => run(async () => onDone(await call<SignOverview>('POST', `/documents/${doc.id}/approve`, { readToEnd: true, readSeconds: seconds(), code: code || null })))
  const sendCode = () => run(async () => { const r = await call<OtpSent>('POST', `/documents/${doc.id}/otp`); setOtp(r) })
  const poll = (r: SignRequestStatus) => {
    timer.current = window.setTimeout(async () => {
      try {
        const s = await call<SignRequestStatus>('GET', `/documents/${doc.id}/mobile/${r.requestId}`)
        setReq(s)
        if (s.status === 'Pending') poll(s)
        else if (s.status === 'Signed') onDone(await call<SignOverview>('GET', '/documents'))
      } catch (e) { setError(errText(e)) }
    }, 2000)
  }
  const mobile = () => run(async () => { const r = await call<SignRequestStatus>('POST', `/documents/${doc.id}/mobile`); setReq(r); if (r.status === 'Pending') poll(r) })
  const esignDownload = () => run(async () => {
    const r = await call<{ dataBase64: string; fileName: string }>('GET', `/documents/${doc.id}/esign`)
    saveBlob(new Blob([Uint8Array.from(atob(r.dataBase64), (c) => c.charCodeAt(0))], { type: 'text/plain' }), r.fileName)
  })
  const esignUpload = (file: File) => run(async () => {
    const buf = new Uint8Array(await file.arrayBuffer())
    const text = new TextDecoder().decode(buf).trim()
    const b64 = /^[A-Za-z0-9+/=\s]+$/.test(text) ? text.replace(/\s/g, '') : btoa(String.fromCharCode(...buf))
    onDone(await call<SignOverview>('POST', `/documents/${doc.id}/esign`, { signatureBase64: b64 }))
  })
  const esignSim = () => run(async () => onDone(await call<SignOverview>('POST', `/documents/${doc.id}/esign/simulate`)))

  const strong = doc.method === 'MobileSignature' || doc.method === 'ESignature'
  return (
    <Stack spacing={2} sx={{ pt: 2, pb: 22 }}>
      <Stack direction="row" justifyContent="space-between" alignItems="center">
        <Button size="small" onClick={onBack}>← Tüm belgeler</Button>
        <Typography variant="caption" color="text.secondary">Belge {index + 1} / {total}</Typography>
      </Stack>
      <Typography variant="h1" sx={{ fontSize: 22 }}>{doc.title}</Typography>
      <Stack direction="row" spacing={1}><Chip size="small" label={doc.methodLabel} sx={{ bgcolor: strong || doc.method === 'WetSignature' ? colors.legalSoft : colors.sealSoft, color: strong || doc.method === 'WetSignature' ? colors.legal : colors.seal }} /><Chip size="small" label={`${doc.pageCount} sayfa`} variant="outlined" /></Stack>
      {doc.legalNote && <Typography variant="body2" color="text.secondary">{doc.legalNote}</Typography>}
      <Box sx={{ bgcolor: colors.ground, p: doc.source === 'Pdf' ? 0 : 1.5, borderRadius: 2 }}>
        {doc.source === 'Pdf'
          ? <PdfViewer load={() => call<Blob>('GET', `/documents/${doc.id}/file`)} onRendered={() => setReady(true)} />
          : <DocumentPreview content={doc.content ?? ''} />}
      </Box>
      <Typography ref={end} variant="caption" sx={{ textAlign: 'center', fontFamily: 'monospace', color: 'text.secondary' }}>— belge sonu · {doc.code} —</Typography>

      <Box sx={{ position: 'fixed', left: 0, right: 0, bottom: 0, bgcolor: '#fff', borderTop: `1px solid ${colors.line}`, pb: 'calc(12px + env(safe-area-inset-bottom, 0px))', pt: 1.5, zIndex: 5 }}>
        <Container maxWidth="sm">
          <Stack spacing={1}>
            {error && <Alert severity="error">{error}</Alert>}
            {doc.rejectReason && !doc.employeeDone && <Alert severity="warning">Bu belgeyi onaylamadınız: “{doc.rejectReason}”. İK sizinle iletişime geçecek; fikrinizi değiştirirseniz aşağıdan onaylayabilirsiniz.</Alert>}
            {rejecting ? (
              <>
                <TextField id="reject-reason" label="Neden onaylamıyorsunuz?" value={reason} onChange={(e) => setReason(e.target.value)} multiline minRows={2} autoFocus
                  helperText="Gerekçeniz insan kaynaklarına iletilir ve kayıt altına alınır." />
                <Stack direction="row" spacing={1}>
                  <Button onClick={() => setRejecting(false)} sx={{ flex: 1 }}>Vazgeç</Button>
                  <Button variant="contained" color="error" onClick={reject} disabled={busy || reason.trim().length < 5} sx={{ flex: 2 }}>Onaylamıyorum</Button>
                </Stack>
              </>
            ) : doc.employeeDone ? (
              <Alert severity="success">Bu belgeyi onayladınız.</Alert>
            ) : strong ? (
              <>
                <FormControlLabel disabled={!read} control={<Checkbox checked={agree} onChange={(e) => setAgree(e.target.checked)} color="secondary" />} label={<Typography variant="body2" sx={{ fontWeight: 500 }}>Okudum, anladım; imzalamak istiyorum.</Typography>} />
                {!read && <Typography variant="caption" color="text.secondary" textAlign="center">İmzalamak için belgenin sonuna kadar kaydırın.</Typography>}
                {doc.method === 'MobileSignature' && (req?.status === 'Pending'
                  ? <Alert severity="info">{req.message}{req.isSimulation ? ' (Demo: birkaç saniyede otomatik onaylanır.)' : ''}</Alert>
                  : <Button variant="contained" color="error" size="large" disabled={!agree || busy} onClick={mobile}>Mobil imza ile imzala</Button>)}
                {req && req.status !== 'Pending' && req.status !== 'Signed' && <Alert severity="warning">{req.message}</Alert>}
                {doc.method === 'ESignature' && (
                  <>
                    <Stack direction="row" spacing={1}>
                      <Button variant="outlined" disabled={!agree || busy} onClick={esignDownload} sx={{ flex: 1 }}>Belgeyi indir</Button>
                      <Button variant="contained" color="error" component="label" disabled={!agree || busy} sx={{ flex: 1 }}>İmzayı yükle<input hidden type="file" accept=".p7s,.p7m,.sig,.txt" onChange={(e) => e.target.files?.[0] && esignUpload(e.target.files[0])} /></Button>
                    </Stack>
                    <Typography variant="caption" color="text.secondary">Belgeyi e-imza yazılımınızla imzalayıp oluşan .p7s dosyasını yükleyin.</Typography>
                    {simulation && <Button size="small" color="warning" disabled={!agree || busy} onClick={esignSim}>Demo: e-imzayı simüle et</Button>}
                  </>
                )}
              </>
            ) : (
              <>
                <FormControlLabel disabled={!read} control={<Checkbox checked={agree} onChange={(e) => setAgree(e.target.checked)} color="secondary" />}
                  label={<Typography variant="body2" sx={{ fontWeight: 500 }}>{doc.method === 'WetSignature' ? 'Okudum; kâğıt nüshayı ıslak imzayla imzalayacağım.' : 'Okudum, anladım, onaylıyorum.'}</Typography>} />
                {!read && <Typography variant="caption" color="text.secondary" textAlign="center">Onaylamak için belgenin sonuna kadar kaydırın.</Typography>}
                {doc.method === 'SmsOtp' && agree && (otp ? (
                  <>
                    {otp.devCode && <Alert severity="info">Demo kodu: <b>{otp.devCode}</b></Alert>}
                    <TextField id="doc-code" label={`${otp.sentTo} adresine gelen kod`} value={code} onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
                      slotProps={{ htmlInput: { inputMode: 'numeric', autoComplete: 'one-time-code' } }} />
                  </>
                ) : <Button variant="outlined" onClick={sendCode} disabled={busy}>Bu belge için kod gönder</Button>)}
                <Button variant="contained" color="secondary" size="large" disabled={!agree || busy || (doc.method === 'SmsOtp' && code.length !== 6)} onClick={approve}>
                  Onayla ve devam et
                </Button>
              </>
            )}
            {!doc.employeeDone && !rejecting && !doc.rejectReason && <Button size="small" color="inherit" onClick={() => setRejecting(true)} sx={{ color: 'text.secondary' }}>Bu belgeyi onaylamıyorum</Button>}
          </Stack>
        </Container>
      </Box>
    </Stack>
  )
}

function Finish({ overview, call, simulation, onDone, onBack }: { overview: SignOverview; call: Call; simulation: boolean; onDone: (o: SignOverview) => void; onBack: () => void }) {
  const [agree, setAgree] = useState(false)
  const [signature, setSignature] = useState<string | null>(null)
  const [otp, setOtp] = useState<OtpSent | null>(null)
  const [error, setError] = useState('')
  const send = async () => { setError(''); try { setOtp(await call<OtpSent>('POST', '/complete/otp')) } catch (e) { setError(errText(e)) } }
  const complete = async (code: string) => { setError(''); try { onDone(await call<SignOverview>('POST', '/complete', { code, signature })) } catch (e) { setError(errText(e)) } }
  const pages = overview.documents.reduce((a, x) => a + x.pageCount, 0)
  if (otp) return (
    <>
      {simulation && otp.devCode && <Alert severity="info" sx={{ mt: 2 }}>Demo ortamı: kod <b>{otp.devCode}</b></Alert>}
      <CodeForm title="Son onay kodu" sentTo={otp.sentTo} onSubmit={complete} onResend={send} error={error} />
    </>
  )
  return (
    <Stack spacing={2} sx={{ pt: 3 }}>
      <Typography variant="h1" sx={{ fontSize: 24 }}>Son adım</Typography>
      <Typography color="text.secondary">{overview.documents.length} belgenin tamamını onayladınız. Son olarak imzanızı çizin ve onaylarınızı doğrulama koduyla kesinleştirin.</Typography>
      <Typography variant="subtitle2" sx={{ pt: 1 }}>İmzanız</Typography>
      <SignaturePad onChange={setSignature} />
      <Typography variant="caption" color="text.secondary">İmzanız onayladığınız tüm belgelerin her sayfasına eklenir.</Typography>
      <FormControlLabel control={<Checkbox checked={agree} onChange={(e) => setAgree(e.target.checked)} color="secondary" />}
        label={<Typography variant="body2">{overview.documents.length} belgeyi ({pages} sayfa) okuduğumu ve kendi irademle onayladığımı beyan ederim.</Typography>} />
      {error && <Alert severity="error">{error}</Alert>}
      <Button variant="contained" color="secondary" size="large" disabled={!agree || !signature} onClick={send}>{signature ? 'Son onay kodunu gönder' : 'Önce imzanızı çizin'}</Button>
      <Button onClick={onBack}>Belgelere dön</Button>
    </Stack>
  )
}

function CodeForm({ title, sentTo, onSubmit, onResend, error }: { title: string; sentTo?: string; onSubmit: (code: string) => void; onResend: () => void; error: string }) {
  const [code, setCode] = useState('')
  const [wait, setWait] = useState(60)
  useEffect(() => { const t = setInterval(() => setWait((w) => Math.max(0, w - 1)), 1000); return () => clearInterval(t) }, [])
  return (
    <Stack component="form" spacing={2} sx={{ pt: 4 }} onSubmit={(e) => { e.preventDefault(); onSubmit(code) }}>
      <Typography variant="h1" sx={{ fontSize: 24 }}>{title}</Typography>
      <Typography color="text.secondary">{sentTo} adresine gönderilen 6 haneli kodu girin. Kod 3 dakika geçerlidir.</Typography>
      <TextField id="otp" value={code} onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))} autoFocus placeholder="••••••"
        slotProps={{ htmlInput: { inputMode: 'numeric', autoComplete: 'one-time-code', 'aria-label': '6 haneli kod', style: { fontSize: 28, letterSpacing: '0.5em', textAlign: 'center' } } }} />
      {error && <Alert severity="error">{error}</Alert>}
      <Button type="submit" variant="contained" color="secondary" size="large" disabled={code.length !== 6}>Doğrula</Button>
      <Button disabled={wait > 0} onClick={() => { setWait(60); onResend() }}>{wait > 0 ? `Yeni kod (${wait} sn)` : 'Yeni kod gönder'}</Button>
    </Stack>
  )
}

function Stat({ n, t }: { n: number; t: string }) {
  return (
    <Box sx={{ bgcolor: '#fff', border: `1px solid ${colors.line}`, borderRadius: 2, p: 1.5, textAlign: 'center' }}>
      <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: 26 }}>{n}</Typography>
      <Typography variant="caption" color="text.secondary">{t}</Typography>
    </Box>
  )
}

function Shell({ children, company, progress, counter }: { children: React.ReactNode; company?: string; progress?: number; counter?: string }) {
  return (
    <Box sx={{ minHeight: '100vh', bgcolor: colors.ground }}>
      <Box sx={{ bgcolor: '#fff', borderBottom: `1px solid ${colors.line}`, position: 'sticky', top: 0, zIndex: 4 }}>
        <Container maxWidth="sm" sx={{ py: 1.2 }}>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="body2" sx={{ fontWeight: 600 }}>{company ?? 'İşe giriş evrakları'}</Typography>
            {counter && <Typography variant="caption" color="text.secondary" sx={{ fontVariantNumeric: 'tabular-nums' }}>{counter}</Typography>}
          </Stack>
          {progress !== undefined && <LinearProgress variant="determinate" value={progress} color="secondary" sx={{ mt: 1, height: 4, borderRadius: 2 }} />}
        </Container>
      </Box>
      <Container maxWidth="sm" sx={{ pb: 4 }}>{children}</Container>
      <Typography variant="caption" color="text.secondary" component="p" sx={{ textAlign: 'center', pb: 3 }}>Personel İmza · Bağlantınız şifrelidir</Typography>
    </Box>
  )
}
