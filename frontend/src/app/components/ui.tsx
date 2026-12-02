import { Alert, Box, Button, Chip, Snackbar, Stack, Typography } from '@mui/material'
import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import type { Method, ProcessStatus, DocStatus } from '../../api/types'
import { colors } from '../../theme'

// ---------- Bildirim ----------
type Note = { text: string; severity: 'success' | 'error' | 'info' }
const NoteCtx = createContext<(text: string, severity?: Note['severity']) => void>(() => {})
export function NotifierProvider({ children }: { children: ReactNode }) {
  const [note, setNote] = useState<Note | null>(null)
  const notify = useCallback((text: string, severity: Note['severity'] = 'success') => setNote({ text, severity }), [])
  return (
    <NoteCtx.Provider value={notify}>
      {children}
      <Snackbar open={!!note} autoHideDuration={4500} onClose={() => setNote(null)} anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}>
        {note ? <Alert severity={note.severity} variant="filled" onClose={() => setNote(null)}>{note.text}</Alert> : undefined}
      </Snackbar>
    </NoteCtx.Provider>
  )
}
export const useNotify = () => useContext(NoteCtx)
export const errText = (e: unknown) => (e instanceof Error ? e.message : 'Beklenmeyen bir hata oluştu.')

// ---------- Veri yükleme ----------
export function useLoad<T>(fn: () => Promise<T>, deps: unknown[] = []) {
  const [data, setData] = useState<T | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const [tick, setTick] = useState(0)
  useEffect(() => {
    let alive = true
    setLoading(true)
    fn().then((d) => { if (alive) { setData(d); setError(null) } })
      .catch((e) => { if (alive) setError(errText(e)) })
      .finally(() => { if (alive) setLoading(false) })
    return () => { alive = false }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [...deps, tick])
  return { data, error, loading, reload: () => setTick((t) => t + 1), setData }
}

// ---------- Sayfa başlığı ----------
export function PageHeader({ title, subtitle, actions }: { title: string; subtitle?: ReactNode; actions?: ReactNode }) {
  useEffect(() => { document.title = `${title} · Personel İmza` }, [title])
  return (
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} justifyContent="space-between" alignItems={{ sm: 'flex-end' }} sx={{ mb: 3 }}>
      <Box>
        <Typography variant="h4" component="h1" sx={{ fontSize: { xs: 24, md: 28 } }}>{title}</Typography>
        {subtitle && <Typography color="text.secondary" sx={{ mt: 0.5 }}>{subtitle}</Typography>}
      </Box>
      {actions && <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>{actions}</Stack>}
    </Stack>
  )
}

export function EmptyState({ title, text, action }: { title: string; text: string; action?: ReactNode }) {
  return (
    <Box sx={{ textAlign: 'center', py: 6, px: 2 }}>
      <Typography variant="h6">{title}</Typography>
      <Typography color="text.secondary" sx={{ mt: 1, maxWidth: 440, mx: 'auto' }}>{text}</Typography>
      {action && <Box sx={{ mt: 2.5 }}>{action}</Box>}
    </Box>
  )
}

// ---------- Etiketler ----------
export const methodLabel: Record<Method, string> = {
  Approval: 'Okudum, onaylıyorum', SmsOtp: 'SMS kodlu onay', MobileSignature: 'Mobil imza', ESignature: 'E-imza', WetSignature: 'Islak imza',
}
export function MethodChip({ method }: { method: Method }) {
  const strong = method === 'MobileSignature' || method === 'ESignature' || method === 'WetSignature'
  return <Chip size="small" label={methodLabel[method]} sx={{ bgcolor: strong ? colors.legalSoft : method === 'SmsOtp' ? colors.sealSoft : colors.ground, color: strong ? colors.legal : method === 'SmsOtp' ? colors.seal : colors.inkSoft }} />
}

const statusMap: Record<ProcessStatus, [string, string, string]> = {
  Sent: ['Gönderildi', colors.ground, colors.inkSoft],
  Opened: ['Link açıldı', '#E3ECF8', '#2C5A9E'],
  InProgress: ['Devam ediyor', colors.amberSoft, colors.amber],
  AwaitingEmployer: ['İşveren imzası bekliyor', colors.legalSoft, colors.legal],
  Completed: ['Tamamlandı', colors.sealSoft, colors.seal],
  Cancelled: ['İptal', '#EEE', '#666'],
  Rejected: ['Reddedildi', colors.legalSoft, colors.legal],
}
export function StatusChip({ status, expired, locked }: { status: ProcessStatus; expired?: boolean; locked?: boolean }) {
  if (locked) return <Chip size="small" label="Kilitlendi" sx={{ bgcolor: colors.legalSoft, color: colors.legal }} />
  if (expired && status !== 'Completed' && status !== 'Cancelled' && status !== 'AwaitingEmployer') return <Chip size="small" label="Süresi doldu" sx={{ bgcolor: '#EEE', color: '#666' }} />
  const [l, bg, fg] = statusMap[status]
  return <Chip size="small" label={l} sx={{ bgcolor: bg, color: fg }} />
}
export const docStatusLabel: Record<DocStatus, string> = { Pending: 'Bekliyor', AwaitingEmployer: 'İşveren imzası bekliyor', Completed: 'Tamamlandı', Rejected: 'Reddedildi' }
export const roleLabel = { PlatformAdmin: 'Platform yöneticisi', Owner: 'Şirket sahibi', HrManager: 'İK uzmanı', Viewer: 'İzleyici' } as const

// ---------- Biçimlendirme ----------
export const dt = (s: string | null | undefined) => (s ? new Date(s).toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' }) : '—')
export const d = (s: string | null | undefined) => (s ? new Date(s).toLocaleDateString('tr-TR') : '—')

export function ConfirmButton({ label, confirm, onConfirm, color = 'error', variant = 'outlined' }: {
  label: string; confirm: string; onConfirm: () => Promise<void> | void; color?: 'error' | 'primary' | 'secondary'; variant?: 'outlined' | 'text' | 'contained'
}) {
  const [ask, setAsk] = useState(false)
  if (!ask) return <Button color={color} variant={variant} onClick={() => setAsk(true)}>{label}</Button>
  return (
    <Stack direction="row" spacing={1} alignItems="center">
      <Typography variant="body2">{confirm}</Typography>
      <Button color={color} variant="contained" size="small" onClick={async () => { await onConfirm(); setAsk(false) }}>Evet</Button>
      <Button size="small" onClick={() => setAsk(false)}>Vazgeç</Button>
    </Stack>
  )
}
