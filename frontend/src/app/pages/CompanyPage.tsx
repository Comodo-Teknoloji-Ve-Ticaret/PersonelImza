import { Alert, Button, Card, CardContent, FormControlLabel, Stack, Switch, TextField, Typography } from '@mui/material'
import { useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { Company } from '../../api/types'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { d, errText, PageHeader, useLoad, useNotify } from '../components/ui'

export default function CompanyPage() {
  const { can } = useAuth()
  const owner = can('Owner')
  const notify = useNotify()
  const { data } = useLoad(() => api.get<Company>('/company'))
  const [f, setF] = useState({ name: '', shortName: '', taxNumber: '', taxOffice: '', address: '', phone: '', email: '', linkValidDays: 7, autoReminders: true })
  const [error, setError] = useState('')
  useEffect(() => { if (data) setF({ name: data.name, shortName: data.shortName, taxNumber: data.taxNumber ?? '', taxOffice: data.taxOffice ?? '', address: data.address ?? '', phone: data.phone ?? '', email: data.email ?? '', linkValidDays: data.linkValidDays, autoReminders: data.autoReminders }) }, [data])
  if (!data) return <Loading />
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement>) => setF({ ...f, [k]: e.target.value })
  const save = async () => { try { await api.put('/company', f); notify('Şirket bilgileri kaydedildi'); setError('') } catch (e) { setError(errText(e)) } }
  return (
    <>
      <PageHeader title="Şirket bilgileri" subtitle={`Paket: ${data.planName}${data.planEndsAt ? ` · bitiş ${d(data.planEndsAt)}` : ''}`} actions={owner && <Button variant="contained" onClick={save}>Kaydet</Button>} />
      <Card sx={{ maxWidth: 760 }}>
        <CardContent>
          <Stack spacing={2}>
            <Typography variant="body2" color="text.secondary">Bu bilgiler belgelerde ({'{{sirket_unvani}}'}, {'{{sirket_adresi}}'}, {'{{vergi_no}}'}) ve SMS'lerde kullanılır.</Typography>
            <TextField id="c-name" label="Ticari unvan" value={f.name} onChange={set('name')} disabled={!owner} />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <TextField id="c-short" label="Kısa ad (SMS'te görünür)" value={f.shortName} onChange={set('shortName')} disabled={!owner} />
              <TextField id="c-days" label="Link geçerlilik süresi (gün)" type="number" value={f.linkValidDays} onChange={(e) => setF({ ...f, linkValidDays: Number(e.target.value) })} disabled={!owner} />
            </Stack>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <TextField id="c-tax" label="Vergi no" value={f.taxNumber} onChange={set('taxNumber')} disabled={!owner} />
              <TextField id="c-office" label="Vergi dairesi" value={f.taxOffice} onChange={set('taxOffice')} disabled={!owner} />
            </Stack>
            <TextField id="c-addr" label="Adres" value={f.address} onChange={set('address')} multiline minRows={2} disabled={!owner} />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <TextField id="c-phone" label="Telefon" value={f.phone} onChange={set('phone')} disabled={!owner} />
              <TextField id="c-email" label="E-posta" value={f.email} onChange={set('email')} disabled={!owner} />
            </Stack>
            <FormControlLabel disabled={!owner} control={<Switch checked={f.autoReminders} onChange={(e) => setF({ ...f, autoReminders: e.target.checked })} />}
              label="Otomatik hatırlatma: evraklarını 48 saat içinde bitirmeyen personele yeni linkle SMS gönder (en fazla 2 kez)" />
            {error && <Alert severity="error">{error}</Alert>}
          </Stack>
        </CardContent>
      </Card>
    </>
  )
}
