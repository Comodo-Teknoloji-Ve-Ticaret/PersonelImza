import { Alert, Box, Button, Card, CardContent, Link as MuiLink, Stack, TextField, Typography } from '@mui/material'
import { useEffect, useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { login, loginTwoFactor } from '../../api/client'
import { Logo } from '../../marketing/MarketingLayout'
import { colors } from '../../theme'
import { useAuth } from '../auth'
import { errText } from '../components/ui'

export function LoginPage() {
  const { user, ready } = useAuth()
  const nav = useNavigate()
  const loc = useLocation() as { state?: { from?: string } }
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [challenge, setChallenge] = useState<string | null>(null)
  const [code, setCode] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  useEffect(() => { document.title = 'Giriş · Personel İmza' }, [])
  if (ready && user) return <Navigate to={loc.state?.from ?? '/panel'} replace />

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError('')
    setBusy(true)
    try {
      if (challenge) {
        await loginTwoFactor(challenge, code)
        nav(loc.state?.from ?? '/panel', { replace: true })
      } else {
        const r = await login(email, password)
        if (r.requiresTwoFactor) setChallenge(r.challengeToken)
        else nav(loc.state?.from ?? '/panel', { replace: true })
      }
    } catch (err) {
      setError(errText(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', bgcolor: colors.ground, p: 2 }}>
      <Stack spacing={3} sx={{ width: '100%', maxWidth: 400 }}>
        <Box sx={{ display: 'flex', justifyContent: 'center' }}><Logo /></Box>
        <Card>
          <CardContent sx={{ p: 4 }}>
            <Stack component="form" spacing={2.2} onSubmit={submit}>
              <Typography variant="h5" component="h1">{challenge ? 'İki adımlı doğrulama' : 'Panele giriş'}</Typography>
              {challenge ? (
                <>
                  <Typography variant="body2" color="text.secondary">Doğrulama uygulamanızdaki 6 haneli kodu girin.</Typography>
                  <TextField id="code" label="Doğrulama kodu" value={code} onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))} autoFocus
                    autoComplete="one-time-code" slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
                </>
              ) : (
                <>
                  <TextField id="email" label="E-posta" type="email" value={email} onChange={(e) => setEmail(e.target.value)} autoComplete="username" autoFocus required />
                  <TextField id="password" label="Şifre" type="password" value={password} onChange={(e) => setPassword(e.target.value)} autoComplete="current-password" required />
                </>
              )}
              {error && <Alert severity="error">{error}</Alert>}
              <Button type="submit" variant="contained" size="large" disabled={busy}>{busy ? 'Kontrol ediliyor…' : challenge ? 'Doğrula' : 'Giriş yap'}</Button>
              {challenge && <Button onClick={() => { setChallenge(null); setCode('') }}>Geri dön</Button>}
            </Stack>
          </CardContent>
        </Card>
        <Typography variant="body2" color="text.secondary" textAlign="center">
          Hesabınız yok mu? <MuiLink component={Link} to="/demo">Ücretsiz deneyin</MuiLink>
        </Typography>
      </Stack>
    </Box>
  )
}
