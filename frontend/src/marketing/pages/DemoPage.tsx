import { Alert, Box, Button, Card, CardContent, Checkbox, FormControlLabel, MenuItem, Stack, TextField, Typography } from '@mui/material'
import CheckIcon from '@mui/icons-material/Check'
import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { brand } from '../../site/config'
import { colors } from '../../theme'
import { Section } from '../components/Blocks'

const API = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '')

export function DemoPage() {
  const [params] = useSearchParams()
  const [f, setF] = useState({ fullName: '', companyName: '', phone: '', email: '', employeeCount: '', message: '', website: '' })
  const [consent, setConsent] = useState(false)
  const [state, setState] = useState<'idle' | 'sending' | 'done'>('idle')
  const [error, setError] = useState('')
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement>) => setF({ ...f, [k]: e.target.value })

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError('')
    setState('sending')
    try {
      const res = await fetch(`${API}/api/public/demo-request`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ ...f, consent, source: [params.get('paket'), params.get('utm_source'), params.get('utm_campaign')].filter(Boolean).join(' / ') || 'site' }),
      })
      if (!res.ok) {
        const body = await res.json().catch(() => null)
        throw new Error(body?.title ?? 'Talep gönderilemedi.')
      }
      setState('done')
    } catch (err) {
      setState('idle')
      setError(err instanceof Error && err.message !== 'Failed to fetch' ? err.message : `Talep gönderilemedi. Lütfen ${brand.email} adresine yazın.`)
    }
  }

  return (
    <Section eyebrow="Ücretsiz deneme" title={`${brand.trialDays} gün ücretsiz deneyin`}
      intro="Formu doldurun, aynı iş günü içinde sizi arayıp hesabınızı açalım. Kredi kartı istemiyoruz.">
      <Box sx={{ display: 'grid', gap: 4, gridTemplateColumns: { xs: '1fr', md: '1.2fr 1fr' }, alignItems: 'start' }}>
        <Card>
          <CardContent sx={{ p: { xs: 2.5, md: 4 } }}>
            {state === 'done' ? (
              <Stack spacing={2} alignItems="flex-start">
                <Typography variant="h5" component="p">Talebiniz alındı</Typography>
                <Typography color="text.secondary">Teşekkürler {f.fullName.split(' ')[0]}. Ekibimiz {f.phone} numarasından size ulaşacak.</Typography>
                <Button component={Link} to="/e-imza">Bu arada süreci inceleyin</Button>
              </Stack>
            ) : (
              <Stack component="form" spacing={2} onSubmit={submit} noValidate={false}>
                <TextField id="demo-name" label="Ad soyad" required value={f.fullName} onChange={set('fullName')} autoComplete="name" />
                <TextField id="demo-company" label="Şirket adı" required value={f.companyName} onChange={set('companyName')} autoComplete="organization" />
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                  <TextField id="demo-phone" label="Cep telefonu" required value={f.phone} onChange={set('phone')} autoComplete="tel" inputMode="tel" />
                  <TextField id="demo-email" label="E-posta" type="email" value={f.email} onChange={set('email')} autoComplete="email" />
                </Stack>
                <TextField id="demo-size" select label="Çalışan sayısı" value={f.employeeCount} onChange={set('employeeCount')}>
                  {['1-9', '10-49', '50-249', '250-999', '1000+'].map((o) => <MenuItem key={o} value={o}>{o}</MenuItem>)}
                </TextField>
                <TextField id="demo-msg" label="Mesajınız (isteğe bağlı)" multiline minRows={3} value={f.message} onChange={set('message')} />
                {/* Bal küpü: insanlar görmez */}
                <Box aria-hidden sx={{ position: 'absolute', left: -9999, width: 1, height: 1, overflow: 'hidden' }}>
                  <label htmlFor="demo-website">Web sitesi</label>
                  <input id="demo-website" tabIndex={-1} autoComplete="off" value={f.website} onChange={set('website')} />
                </Box>
                <FormControlLabel control={<Checkbox id="demo-consent" checked={consent} onChange={(e) => setConsent(e.target.checked)} required />}
                  label={<Typography variant="body2"><Link to="/kvkk">Aydınlatma metnini</Link> okudum; talebim için benimle iletişime geçilmesini kabul ediyorum.</Typography>} />
                {error && <Alert severity="error">{error}</Alert>}
                <Button type="submit" variant="contained" color="secondary" size="large" disabled={state === 'sending'}>
                  {state === 'sending' ? 'Gönderiliyor…' : 'Deneme hesabı istiyorum'}
                </Button>
              </Stack>
            )}
          </CardContent>
        </Card>
        <Stack spacing={2}>
          <Typography variant="h6" component="h2">Denemede neler var?</Typography>
          {['Tüm özellikler açık', '14 hazır işe giriş belgesi kurulu gelir', 'Kendi belgelerinizi yüklemenize yardım ediyoruz', 'İlk personelinizi birlikte gönderiyoruz', 'Deneme bitince otomatik ücret çekilmez'].map((t) => (
            <Stack key={t} direction="row" spacing={1} alignItems="center"><CheckIcon sx={{ color: colors.seal }} fontSize="small" /><Typography>{t}</Typography></Stack>
          ))}
          <Typography variant="body2" color="text.secondary" sx={{ pt: 2 }}>Hemen konuşmak isterseniz: {brand.phone} · {brand.email}</Typography>
        </Stack>
      </Box>
    </Section>
  )
}
