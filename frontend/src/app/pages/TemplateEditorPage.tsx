import { Alert, Box, Button, Card, CardContent, Checkbox, Chip, FormControlLabel, MenuItem, Stack, Switch, Tab, Tabs, TextField, Typography } from '@mui/material'
import { useEffect, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { api } from '../../api/client'
import type { Method, Template } from '../../api/types'
import { colors } from '../../theme'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { d, errText, methodLabel, PageHeader, useLoad, useNotify } from '../components/ui'
import { DocumentPreview } from '../components/DocumentPreview'
import { PdfViewer } from '../components/PdfViewer'

const methodHelp: Record<Method, string> = {
  Approval: 'SMS ile girişi doğrulanmış personel belgeyi okuyup onaylar. Bilgilendirme belgeleri için.',
  SmsOtp: 'Bu belge için ayrıca SMS kodu girilir. Açık rıza, taahhüt gibi önemli beyanlar için.',
  MobileSignature: 'Güvenli elektronik imza. Yazılı şekil gereken belgeler için (iş sözleşmesi, rekabet yasağı, fazla çalışma onayı).',
  ESignature: 'Akıllı kart / token ile güvenli elektronik imza.',
  WetSignature: 'Personel online okur, kâğıt nüshayı imzalar; İK teslim aldığını işaretler.',
}

export default function TemplateEditorPage() {
  const { id } = useParams()
  const isNew = !id
  const { can } = useAuth()
  const write = can('Owner', 'HrManager')
  const nav = useNavigate()
  const notify = useNotify()
  const fields = useLoad(() => api.get<{ key: string; label: string }[]>('/templates/fields'))
  const existing = useLoad(() => (isNew ? Promise.resolve(null) : api.get<Template>(`/templates/${id}`)), [id])
  const [f, setF] = useState({ code: '', title: '', category: '', method: 'Approval' as Method, requiresEmployerSignature: false, legalNote: '', isActive: true, content: '' })
  const [tab, setTab] = useState(0)
  const [preview, setPreview] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const ref = useRef<HTMLTextAreaElement>(null)
  useEffect(() => {
    const t = existing.data
    if (t) setF({ code: t.code, title: t.title, category: t.category ?? '', method: t.method, requiresEmployerSignature: t.requiresEmployerSignature, legalNote: t.legalNote ?? '', isActive: t.isActive, content: t.content })
  }, [existing.data])
  const isPdf = existing.data?.source === 'Pdf'
  const uploadVersion = async (file: File) => {
    setBusy(true); setError('')
    try {
      const form = new FormData(); form.append('file', file)
      const t = await api.post<Template>(`/templates/${id}/pdf`, form)
      existing.setData(t); notify(`Yeni sürüm yüklendi (sürüm ${t.currentVersion})`)
    } catch (e) { setError(errText(e)) } finally { setBusy(false) }
  }
  useEffect(() => {
    if (tab !== 1 || isPdf) return
    api.post<{ content: string }>('/templates/preview', { content: f.content }).then((r) => setPreview(r.content)).catch((e) => setPreview(`Önizleme yapılamadı: ${errText(e)}`))
  }, [tab, f.content])

  if (!isNew && !existing.data) return existing.error ? <Alert severity="error">{existing.error}</Alert> : <Loading />
  const insert = (text: string) => {
    const el = ref.current
    const pos = el?.selectionStart ?? f.content.length
    setF({ ...f, content: f.content.slice(0, pos) + text + f.content.slice(pos) })
    setTimeout(() => { el?.focus(); el?.setSelectionRange(pos + text.length, pos + text.length) }, 0)
  }
  const save = async () => {
    setBusy(true); setError('')
    try {
      const t = isNew ? await api.post<Template>('/templates', f) : await api.put<Template>(`/templates/${id}`, f)
      notify(existing.data && t.currentVersion > existing.data.currentVersion ? `Kaydedildi, sürüm ${t.currentVersion} açıldı` : 'Kaydedildi')
      if (isNew) nav(`/panel/belgeler/${t.id}`, { replace: true }); else existing.setData(t)
    } catch (e) { setError(errText(e)) } finally { setBusy(false) }
  }

  return (
    <>
      <PageHeader title={isNew ? 'Yeni belge' : f.title || 'Belge'} subtitle={existing.data ? `Sürüm ${existing.data.currentVersion}` : 'Metni yapıştırın, alanları ekleyin, yöntemi seçin.'}
        actions={write && <Button variant="contained" color="secondary" onClick={save} disabled={busy}>Kaydet</Button>} />
      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', lg: '1fr 340px' }, alignItems: 'start' }}>
        {isPdf ? (
          <Card>
            <CardContent>
              <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} justifyContent="space-between" alignItems={{ sm: 'center' }} sx={{ mb: 2 }}>
                <Box>
                  <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>{existing.data!.pdfFileName} · {existing.data!.pageCount} sayfa</Typography>
                  <Typography variant="body2" color="text.secondary">Önizlemede örnek personel bilgileri basılıdır. Gönderimde her personelin kendi adı ve T.C. kimlik numarası basılır.</Typography>
                </Box>
                {write && <Button variant="outlined" component="label" disabled={busy}>Yeni sürüm yükle<input hidden type="file" accept="application/pdf,.pdf" onChange={(e) => e.target.files?.[0] && uploadVersion(e.target.files[0])} /></Button>}
              </Stack>
              <Box sx={{ bgcolor: colors.ground, p: 1.5, borderRadius: 1 }}>
                <PdfViewer key={existing.data!.currentVersion} load={() => api.get<Blob>(`/templates/${id}/file?preview=true`)} />
              </Box>
            </CardContent>
          </Card>
        ) : (
        <Card>
          <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ px: 2, borderBottom: 1, borderColor: 'divider' }}>
            <Tab label="Metin" /><Tab label="Personelin göreceği hali" />
          </Tabs>
          <CardContent>
            {tab === 0 ? (
              <Stack spacing={1.5}>
                <Typography variant="body2" color="text.secondary">Başlık için satıra "## " ile başlayın. Paragrafları boş satırla ayırın. Sayfa ayırmak için ayrı satıra ---sayfa--- yazın. Personelin dolduracağı boşluk için [[Etiket]] (uzun metin: [[Etiket|uzun]]) yazın. Tablo satırları "| hücre | hücre |" şeklindedir.</Typography>
                <Stack direction="row" spacing={0.8} flexWrap="wrap" useFlexGap>
                  {fields.data?.map((x) => <Chip key={x.key} size="small" label={x.label} onClick={() => write && insert(`{{${x.key}}}`)} variant="outlined" />)}
                  <Chip size="small" label="Personel dolduracak" onClick={() => write && insert('[[Alan adı]]')} variant="outlined" color="warning" />
                  <Chip size="small" label="Tablo" onClick={() => write && insert('\n| Başlık 1 | Başlık 2 |\n| hücre | hücre |\n')} variant="outlined" />
                  <Chip size="small" label="Sayfa sonu" onClick={() => write && insert('\n---sayfa---\n')} variant="outlined" color="secondary" />
                </Stack>
                <TextField id="t-content" multiline minRows={22} value={f.content} onChange={(e) => setF({ ...f, content: e.target.value })} inputRef={ref}
                  slotProps={{ htmlInput: { readOnly: !write, style: { fontFamily: 'ui-monospace, Menlo, monospace', fontSize: 13.5, lineHeight: 1.6 } } }} />
              </Stack>
            ) : <Box sx={{ bgcolor: colors.ground, p: 2, borderRadius: 1 }}><DocumentPreview content={preview} /></Box>}
          </CardContent>
        </Card>
        )}
        <Stack spacing={2}>
          <Card>
            <CardContent>
              <Stack spacing={2}>
                <TextField id="t-code" label="Kod" value={f.code} onChange={(e) => setF({ ...f, code: e.target.value.toUpperCase() })} disabled={!write} helperText="Örn. IGE-15" />
                <TextField id="t-title" label="Belge adı" value={f.title} onChange={(e) => setF({ ...f, title: e.target.value })} disabled={!write} />
                <TextField id="t-cat" label="Kategori" value={f.category} onChange={(e) => setF({ ...f, category: e.target.value })} disabled={!write} />
                <TextField id="t-method" select label="İmza yöntemi" value={f.method} onChange={(e) => setF({ ...f, method: e.target.value as Method })} disabled={!write} helperText={methodHelp[f.method]}>
                  {(Object.keys(methodLabel) as Method[]).map((m) => <MenuItem key={m} value={m}>{methodLabel[m]}</MenuItem>)}
                </TextField>
                <FormControlLabel disabled={!write} control={<Checkbox checked={f.requiresEmployerSignature} onChange={(e) => setF({ ...f, requiresEmployerSignature: e.target.checked })} />} label="İşveren de imzalar (karşı imza)" />
                <TextField id="t-note" label="Hukuki not (personele gösterilir)" value={f.legalNote} onChange={(e) => setF({ ...f, legalNote: e.target.value })} disabled={!write} multiline minRows={2} />
                <FormControlLabel disabled={!write} control={<Switch checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} />} label="Etkin" />
              </Stack>
            </CardContent>
          </Card>
          {existing.data && (
            <Card>
              <CardContent>
                <Typography variant="subtitle2">Sürüm geçmişi</Typography>
                {existing.data.versions.map((v) => (
                  <Typography key={v.version} variant="body2" sx={{ mt: 0.8 }}>Sürüm {v.version} · {d(v.createdAt)}{v.pdfFileName ? ` · ${v.pdfFileName}, ${v.pageCount} s.` : ''} <Typography component="span" variant="caption" sx={{ fontFamily: 'monospace', color: 'text.secondary' }}>{v.contentHash.slice(0, 12)}…</Typography></Typography>
                ))}
              </CardContent>
            </Card>
          )}
        </Stack>
      </Box>
    </>
  )
}
