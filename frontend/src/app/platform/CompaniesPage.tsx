import { Alert, Box, Button, Card, Checkbox, Chip, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Stack, Switch, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { useState } from 'react'
import { api } from '../../api/client'
import type { Company } from '../../api/types'
import { Loading } from '../components/Loading'
import { d, errText, PageHeader, useLoad, useNotify } from '../components/ui'

export default function CompaniesPage() {
  const { data, error, reload } = useLoad(() => api.get<Company[]>('/platform/companies'))
  const [edit, setEdit] = useState<Company | 'new' | null>(null)
  return (
    <>
      <PageHeader title="Müşteri şirketler" subtitle="Hesap açma, paket ve erişim yönetimi. Şirketlerin personel verisini göremezsiniz."
        actions={<Button variant="contained" color="secondary" onClick={() => setEdit('new')}>Şirket aç</Button>} />
      {error && <Alert severity="error">{error}</Alert>}
      <Card>
        {!data ? <Loading /> : (
          <Box sx={{ overflowX: 'auto' }}>
            <Table>
              <TableHead><TableRow><TableCell>Şirket</TableCell><TableCell>Paket</TableCell><TableCell>Bitiş</TableCell><TableCell>Kullanıcı</TableCell><TableCell>Süreç</TableCell><TableCell>Durum</TableCell><TableCell /></TableRow></TableHead>
              <TableBody>
                {data.map((c) => (
                  <TableRow key={c.id}>
                    <TableCell sx={{ fontWeight: 500 }}>{c.name}<Typography variant="caption" display="block" color="text.secondary">{c.email ?? ''} · açılış {d(c.createdAt)}</Typography></TableCell>
                    <TableCell>{c.planName}</TableCell>
                    <TableCell>{d(c.planEndsAt)}</TableCell>
                    <TableCell>{c.userCount}</TableCell>
                    <TableCell>{c.processCount}</TableCell>
                    <TableCell>{c.isActive ? <Chip size="small" color="success" label="Etkin" /> : <Chip size="small" label="Pasif" />}</TableCell>
                    <TableCell align="right"><Button size="small" onClick={() => setEdit(c)}>Düzenle</Button></TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </Box>
        )}
      </Card>
      {edit && <CompanyDialog company={edit === 'new' ? null : edit} onClose={(s) => { setEdit(null); if (s) reload() }} />}
    </>
  )
}

function CompanyDialog({ company, onClose }: { company: Company | null; onClose: (saved?: boolean) => void }) {
  const notify = useNotify()
  const [f, setF] = useState({
    name: company?.name ?? '', shortName: company?.shortName ?? '', taxNumber: company?.taxNumber ?? '', taxOffice: company?.taxOffice ?? '', address: company?.address ?? '',
    phone: company?.phone ?? '', email: company?.email ?? '', linkValidDays: company?.linkValidDays ?? 7, planName: company?.planName ?? 'Deneme',
    planEndsAt: company?.planEndsAt?.slice(0, 10) ?? new Date(Date.now() + 14 * 864e5).toISOString().slice(0, 10), isActive: company?.isActive ?? true,
  })
  const [owner, setOwner] = useState({ email: '', name: '', password: '' })
  const [library, setLibrary] = useState(true)
  const [error, setError] = useState('')
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement>) => setF({ ...f, [k]: e.target.value })
  const save = async () => {
    try {
      const body = { ...f, planEndsAt: f.planEndsAt ? new Date(f.planEndsAt + 'T23:59:59').toISOString() : null }
      if (company) await api.put(`/platform/companies/${company.id}`, body)
      else await api.post('/platform/companies', { company: body, ownerEmail: owner.email, ownerName: owner.name, ownerPassword: owner.password, installLibrary: library })
      notify('Kaydedildi'); onClose(true)
    } catch (e) { setError(errText(e)) }
  }
  return (
    <Dialog open onClose={() => onClose()} fullWidth maxWidth="sm">
      <DialogTitle>{company ? company.name : 'Yeni müşteri şirket'}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <TextField id="co-name" label="Ticari unvan" value={f.name} onChange={set('name')} />
          <Stack direction="row" spacing={2}>
            <TextField id="co-short" label="Kısa ad (SMS)" value={f.shortName} onChange={set('shortName')} />
            <TextField id="co-tax" label="Vergi no" value={f.taxNumber} onChange={set('taxNumber')} />
          </Stack>
          <Stack direction="row" spacing={2}>
            <TextField id="co-email" label="E-posta" value={f.email} onChange={set('email')} />
            <TextField id="co-phone" label="Telefon" value={f.phone} onChange={set('phone')} />
          </Stack>
          <Stack direction="row" spacing={2}>
            <TextField id="co-plan" label="Paket" value={f.planName} onChange={set('planName')} />
            <TextField id="co-end" label="Paket bitişi" type="date" value={f.planEndsAt} onChange={set('planEndsAt')} slotProps={{ inputLabel: { shrink: true } }} />
          </Stack>
          {company ? <FormControlLabel control={<Switch checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} />} label="Etkin (kapatılırsa tüm oturumları anında düşer)" /> : (
            <>
              <Typography variant="subtitle2" sx={{ pt: 1 }}>Şirket sahibi hesabı</Typography>
              <TextField id="co-oemail" label="E-posta" value={owner.email} onChange={(e) => setOwner({ ...owner, email: e.target.value })} />
              <TextField id="co-oname" label="Ad soyad" value={owner.name} onChange={(e) => setOwner({ ...owner, name: e.target.value })} />
              <TextField id="co-opw" label="Geçici şifre" type="password" value={owner.password} onChange={(e) => setOwner({ ...owner, password: e.target.value })} helperText="İlk girişte değiştirilir" autoComplete="new-password" />
              <FormControlLabel control={<Checkbox checked={library} onChange={(e) => setLibrary(e.target.checked)} />} label="14 hazır belgeyi ve standart seti kur" />
            </>
          )}
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions><Button onClick={() => onClose()}>Vazgeç</Button><Button variant="contained" onClick={save}>Kaydet</Button></DialogActions>
    </Dialog>
  )
}
