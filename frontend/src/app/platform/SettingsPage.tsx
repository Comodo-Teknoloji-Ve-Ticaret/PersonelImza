import { Alert, Button, Card, CardContent, Stack, TextField, Typography } from '@mui/material'
import { useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { Setting } from '../../api/types'
import { Loading } from '../components/Loading'
import { errText, PageHeader, useLoad, useNotify } from '../components/ui'

export default function SettingsPage() {
  const { data, reload } = useLoad(() => api.get<Setting[]>('/platform/settings'))
  const notify = useNotify()
  const [values, setValues] = useState<Record<string, string>>({})
  const [error, setError] = useState('')
  useEffect(() => { if (data) setValues(Object.fromEntries(data.map((s) => [s.key, s.isSecret ? '' : s.value ?? '']))) }, [data])
  if (!data) return <Loading />
  const groups = [...new Set(data.map((s) => s.group))]
  const save = async () => {
    try {
      // Gizli alanlar boş bırakılırsa mevcut değer korunur.
      await api.put('/platform/settings', { values })
      notify('Ayarlar kaydedildi'); reload(); setError('')
    } catch (e) { setError(errText(e)) }
  }
  return (
    <>
      <PageHeader title="Entegrasyonlar" subtitle="SMS, e-posta ve mobil imza sağlayıcıları. Gizli değerler şifreli saklanır, ekranda gösterilmez."
        actions={<Button variant="contained" onClick={save}>Kaydet</Button>} />
      {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
      <Stack spacing={2} sx={{ maxWidth: 760 }}>
        {groups.map((g) => (
          <Card key={g}>
            <CardContent>
              <Typography variant="h6" component="h2" sx={{ mb: 2 }}>{g}</Typography>
              <Stack spacing={2}>
                {data.filter((s) => s.group === g).map((s) => (
                  <TextField key={s.key} id={`set-${s.key}`} label={s.label} type={s.isSecret ? 'password' : 'text'} value={values[s.key] ?? ''}
                    onChange={(e) => setValues({ ...values, [s.key]: e.target.value })} autoComplete="off"
                    helperText={s.isSecret ? (s.hasValue ? 'Kayıtlı. Değiştirmek için yeni değeri girin.' : 'Kayıtlı değil') : s.hint ?? ' '} />
                ))}
              </Stack>
            </CardContent>
          </Card>
        ))}
      </Stack>
    </>
  )
}
