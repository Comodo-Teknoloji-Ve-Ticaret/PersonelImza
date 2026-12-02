import { Box, Button, Checkbox, FormControlLabel, LinearProgress, Stack, TextField, Typography } from '@mui/material'
import { useEffect, useRef, useState } from 'react'
import { colors } from '../../theme'

/**
 * Ana sayfadaki canlı demo: ziyaretçi personelin telefonunda olacakları kendisi dener.
 * Hiçbir veri sunucuya gitmez; her şey tarayıcıda canlandırılır.
 */
type Step = 'sms' | 'code' | 'doc' | 'mobile' | 'done'

const DOCS = [
  { code: 'IGE-02', title: 'KVKK Çalışan Aydınlatma Metni', method: 'Okudum, onaylıyorum', text: '6698 sayılı Kanun uyarınca kişisel verileriniz, veri sorumlusu sıfatıyla Örnek Gıda Ltd. Şti. tarafından iş sözleşmesinin kurulması ve ifası, bordro ve SGK işlemleri amacıyla işlenir. Verileriniz yasal yükümlülükler kapsamında SGK ve vergi dairesiyle paylaşılır. KVKK md. 11 kapsamındaki haklarınız için İK birimine başvurabilirsiniz.' },
  { code: 'IGE-01', title: 'Belirsiz Süreli İş Sözleşmesi', method: 'Mobil imza', text: 'Bu sözleşme Örnek Gıda Ltd. Şti. ile Ayşe Demir arasında belirsiz süreli olarak düzenlenmiştir. İşçi Satış Temsilcisi olarak işe alınmıştır. İşe başlama tarihi 04.01.2027\'dir. İlk iki ay deneme süresidir. Haftalık çalışma süresi 45 saattir.' },
]

export function LiveDemo() {
  const [step, setStep] = useState<Step>('sms')
  const [code, setCode] = useState('')
  const [doc, setDoc] = useState(0)
  const [read, setRead] = useState(false)
  const [agree, setAgree] = useState(false)
  const [error, setError] = useState('')
  const timer = useRef<number>(0)
  useEffect(() => () => window.clearTimeout(timer.current), [])

  const reset = () => { setStep('sms'); setCode(''); setDoc(0); setRead(false); setAgree(false); setError('') }
  const progress = step === 'done' ? 100 : step === 'doc' || step === 'mobile' ? 33 + doc * 33 : step === 'code' ? 15 : 0

  const approve = () => {
    if (DOCS[doc].method === 'Mobil imza') {
      setStep('mobile')
      timer.current = window.setTimeout(() => setStep('done'), 2600)
      return
    }
    setDoc(doc + 1); setRead(false); setAgree(false)
  }

  return (
    <Box aria-label="Personel ekranı canlı demosu" sx={{
      width: '100%', maxWidth: 360, mx: 'auto', height: 600, borderRadius: '34px', border: `10px solid ${colors.ink}`, bgcolor: '#fff',
      boxShadow: '0 30px 60px -20px rgba(18,50,74,0.35)', overflow: 'hidden', display: 'flex', flexDirection: 'column', position: 'relative',
    }}>
      <Box sx={{ px: 2, pt: 1.5, pb: 1, borderBottom: `1px solid ${colors.line}` }}>
        <Stack direction="row" justifyContent="space-between"><Typography variant="caption" color="text.secondary">Örnek Gıda Ltd. Şti.</Typography><Typography variant="caption" color="text.secondary">Canlı demo</Typography></Stack>
        <LinearProgress variant="determinate" value={progress} color="secondary" sx={{ mt: 1, height: 4, borderRadius: 2 }} />
      </Box>

      {step === 'sms' && (
        <Stack spacing={2} sx={{ p: 2.5, flex: 1, bgcolor: colors.ground }}>
          <Box sx={{ bgcolor: '#fff', borderRadius: 3, p: 1.5, boxShadow: 1 }}>
            <Typography variant="caption" color="text.secondary">ORNEKGIDA · şimdi</Typography>
            <Typography variant="body2">Merhaba Ayşe, işe giriş evraklarınızı online onaylamak için: personelimza.com.tr/imza/7KX2… Link 7 gün geçerlidir.</Typography>
          </Box>
          <Typography variant="body2" color="text.secondary">Personel SMS'teki linke dokunur. Uygulama indirmez, hesap açmaz.</Typography>
          <Box sx={{ flex: 1 }} />
          <Button variant="contained" color="secondary" size="large" onClick={() => setStep('code')}>Linke dokun</Button>
        </Stack>
      )}

      {step === 'code' && (
        <Stack spacing={2} sx={{ p: 2.5, flex: 1 }}>
          <Typography variant="h6" component="p">Merhaba Ayşe</Typography>
          <Typography variant="body2" color="text.secondary">14 belge sizi bekliyor. Önce 0533 *** ** 04 numaralı telefonunuza gelen kodu girin.</Typography>
          <Box sx={{ bgcolor: colors.ground, borderRadius: 2, p: 1.5 }}>
            <Typography variant="caption" color="text.secondary">SMS (demo)</Typography>
            <Typography variant="body2">Giriş kodunuz: <b>482913</b></Typography>
          </Box>
          <TextField label="6 haneli kod" value={code} onChange={(e) => { setCode(e.target.value.replace(/\D/g, '').slice(0, 6)); setError('') }}
            slotProps={{ htmlInput: { inputMode: 'numeric', style: { letterSpacing: '0.4em', fontSize: 22, textAlign: 'center' } } }} error={!!error} helperText={error || ' '} />
          <Box sx={{ flex: 1 }} />
          <Button variant="contained" color="secondary" size="large" onClick={() => code === '482913' ? setStep('doc') : setError('Kod hatalı. SMS\'teki kodu girin.')}>Doğrula</Button>
        </Stack>
      )}

      {step === 'doc' && (
        <Stack sx={{ flex: 1, minHeight: 0 }}>
          <Box sx={{ flex: 1, overflow: 'auto', p: 2, bgcolor: colors.ground }} onScroll={(e) => {
            const t = e.currentTarget
            if (t.scrollTop + t.clientHeight >= t.scrollHeight - 6) setRead(true)
          }} ref={(el: HTMLDivElement | null) => { if (el && el.scrollHeight <= el.clientHeight + 6 && !read) setRead(true) }}>
            <Box sx={{ bgcolor: '#fff', border: `1px solid ${colors.line}`, borderRadius: 1, p: 2 }}>
              <Typography variant="caption" sx={{ fontFamily: 'monospace', color: 'text.secondary' }}>{DOCS[doc].code} · Belge {doc + 1}/14</Typography>
              <Typography variant="subtitle1" component="p" sx={{ fontWeight: 700, mt: 0.5 }}>{DOCS[doc].title}</Typography>
              <Typography variant="body2" sx={{ mt: 1, lineHeight: 1.7 }}>{DOCS[doc].text}</Typography>
            </Box>
          </Box>
          <Stack spacing={1} sx={{ p: 2, borderTop: `1px solid ${colors.line}` }}>
            <FormControlLabel disabled={!read} control={<Checkbox checked={agree} onChange={(e) => setAgree(e.target.checked)} color="secondary" />}
              label={<Typography variant="body2" sx={{ fontWeight: 500 }}>Okudum, anladım, onaylıyorum.</Typography>} />
            <Button variant="contained" color={DOCS[doc].method === 'Mobil imza' ? 'error' : 'secondary'} size="large" disabled={!agree} onClick={approve}>
              {DOCS[doc].method === 'Mobil imza' ? 'Mobil imza ile imzala' : 'Onayla ve devam et'}
            </Button>
          </Stack>
        </Stack>
      )}

      {step === 'mobile' && (
        <Stack spacing={2} alignItems="center" justifyContent="center" sx={{ flex: 1, p: 3, textAlign: 'center' }}>
          <Box sx={{ width: 44, height: 44, borderRadius: '50%', border: `4px solid ${colors.line}`, borderTopColor: colors.legal, animation: 'spin 1s linear infinite', '@keyframes spin': { to: { transform: 'rotate(360deg)' } }, '@media (prefers-reduced-motion: reduce)': { animation: 'none' } }} />
          <Typography sx={{ fontWeight: 600 }}>Telefonunuzu kontrol edin</Typography>
          <Typography variant="body2" color="text.secondary">Operatörünüz mobil imza onayı gönderdi. Gerçek ekranda personel mesajı onaylayıp mobil imza şifresini girer.</Typography>
        </Stack>
      )}

      {step === 'done' && (
        <Stack spacing={2} alignItems="center" justifyContent="center" sx={{ flex: 1, p: 3, textAlign: 'center' }}>
          <Box sx={{ width: 80, height: 80, borderRadius: '50%', border: `3px solid ${colors.seal}`, color: colors.seal, display: 'grid', placeItems: 'center', fontSize: 38 }} aria-hidden>✓</Box>
          <Typography variant="h6" component="p">Demo tamamlandı</Typography>
          <Typography variant="body2" color="text.secondary">Gerçek süreçte 14 belge bu şekilde biter, personele onaylı PDF kopyası gider, İK panelinde her adım kayıtlıdır.</Typography>
          <Button onClick={reset}>Baştan oyna</Button>
        </Stack>
      )}
    </Box>
  )
}
