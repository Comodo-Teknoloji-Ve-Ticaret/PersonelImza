import { Alert, Box, Button, Card, CardContent, Stack, TextField, Typography } from '@mui/material'
import QRCode from 'qrcode'
import { useState } from 'react'
import { api } from '../../api/client'
import type { User } from '../../api/types'
import { useAuth } from '../auth'
import { errText, PageHeader, roleLabel, useNotify } from '../components/ui'

export default function ProfilePage() {
  const { user, setUser } = useAuth()
  const notify = useNotify()
  const [cur, setCur] = useState('')
  const [next, setNext] = useState('')
  const [pwError, setPwError] = useState('')
  const [setup, setSetup] = useState<{ secret: string; qr: string } | null>(null)
  const [code, setCode] = useState('')
  const [disablePw, setDisablePw] = useState('')
  const [tfError, setTfError] = useState('')
  if (!user) return null
  const refreshMe = async () => setUser(await api.get<User>('/me'))

  const changePw = async () => {
    try { await api.post('/me/password', { currentPassword: cur, newPassword: next }); notify('Şifre değiştirildi. Diğer cihazlardaki oturumlar kapatıldı.'); setCur(''); setNext(''); setPwError(''); await refreshMe() }
    catch (e) { setPwError(errText(e)) }
  }
  const begin = async () => {
    try { const r = await api.post<{ secret: string; otpAuthUri: string }>('/me/2fa/setup'); setSetup({ secret: r.secret, qr: await QRCode.toDataURL(r.otpAuthUri, { margin: 1, width: 200 }) }); setTfError('') }
    catch (e) { setTfError(errText(e)) }
  }
  const enable = async () => {
    try { await api.post('/me/2fa/enable', { code }); notify('İki adımlı doğrulama açıldı'); setSetup(null); setCode(''); await refreshMe() } catch (e) { setTfError(errText(e)) }
  }
  const disable = async () => {
    try { await api.post('/me/2fa/disable', { code, password: disablePw }); notify('İki adımlı doğrulama kapatıldı'); setCode(''); setDisablePw(''); await refreshMe() } catch (e) { setTfError(errText(e)) }
  }

  return (
    <>
      <PageHeader title="Profil ve güvenlik" subtitle={`${user.fullName} · ${roleLabel[user.role]} · ${user.userName}`} />
      {user.mustChangePassword && <Alert severity="warning" sx={{ mb: 2 }}>Devam etmeden önce size verilen geçici şifreyi değiştirin.</Alert>}
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' }, alignItems: 'start' }}>
        <Card>
          <CardContent>
            <Stack spacing={2}>
              <Typography variant="h6" component="h2">Şifre değiştir</Typography>
              <TextField id="pw-cur" label="Mevcut şifre" type="password" value={cur} onChange={(e) => setCur(e.target.value)} autoComplete="current-password" />
              <TextField id="pw-new" label="Yeni şifre" type="password" value={next} onChange={(e) => setNext(e.target.value)} helperText="En az 10 karakter, harf ve rakam" autoComplete="new-password" />
              {pwError && <Alert severity="error">{pwError}</Alert>}
              <Button variant="contained" onClick={changePw} disabled={!cur || !next}>Şifreyi değiştir</Button>
            </Stack>
          </CardContent>
        </Card>
        <Card>
          <CardContent>
            <Stack spacing={2}>
              <Typography variant="h6" component="h2">İki adımlı doğrulama</Typography>
              <Typography variant="body2" color="text.secondary">Girişte şifrenize ek olarak Google Authenticator, Microsoft Authenticator gibi bir uygulamadaki kod istenir. Personel verisine erişen hesaplar için şiddetle önerilir.</Typography>
              {user.twoFactorEnabled ? (
                <>
                  <Alert severity="success">Açık</Alert>
                  <TextField id="tf-code" label="Uygulamadaki kod" value={code} onChange={(e) => setCode(e.target.value)} />
                  <TextField id="tf-pw" label="Şifreniz" type="password" value={disablePw} onChange={(e) => setDisablePw(e.target.value)} />
                  <Button color="error" onClick={disable}>Kapat</Button>
                </>
              ) : setup ? (
                <>
                  <Box component="img" src={setup.qr} alt="Doğrulama uygulaması için QR kod" sx={{ width: 200, height: 200, alignSelf: 'center' }} />
                  <Typography variant="caption" sx={{ fontFamily: 'monospace', textAlign: 'center', wordBreak: 'break-all' }}>{setup.secret}</Typography>
                  <TextField id="tf-code2" label="Uygulamada görünen 6 haneli kod" value={code} onChange={(e) => setCode(e.target.value)} />
                  <Button variant="contained" onClick={enable}>Doğrula ve aç</Button>
                </>
              ) : <Button variant="outlined" onClick={begin}>Kurulumu başlat</Button>}
              {tfError && <Alert severity="error">{tfError}</Alert>}
            </Stack>
          </CardContent>
        </Card>
      </Box>
    </>
  )
}
