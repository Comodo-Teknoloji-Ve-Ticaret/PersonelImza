import { Alert, Box, Button, Card, Checkbox, Chip, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, MenuItem, Stack, Switch, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material'
import { useState } from 'react'
import { api } from '../../api/client'
import type { Role, User } from '../../api/types'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { dt, errText, PageHeader, roleLabel, useLoad, useNotify } from '../components/ui'

/** Şirket sahibi kendi şirketinin kullanıcılarını; platform yöneticisi platform hesaplarını yönetir. */
export default function UsersPage() {
  const { user } = useAuth()
  const platform = user?.role === 'PlatformAdmin'
  const base = platform ? '/platform/admins' : '/users'
  const { data, error, reload } = useLoad(() => api.get<User[]>(base))
  const [edit, setEdit] = useState<User | 'new' | null>(null)
  const notify = useNotify()
  return (
    <>
      <PageHeader title={platform ? 'Platform yöneticileri' : 'Kullanıcılar'} subtitle={platform ? 'Comodo tarafındaki hesaplar' : 'Panele erişen şirket çalışanları'}
        actions={<Button variant="contained" color="secondary" onClick={() => setEdit('new')}>Kullanıcı ekle</Button>} />
      {error && <Alert severity="error">{error}</Alert>}
      <Card>
        {!data ? <Loading /> : (
          <Box sx={{ overflowX: 'auto' }}>
            <Table>
              <TableHead><TableRow><TableCell>Ad soyad</TableCell><TableCell>E-posta</TableCell><TableCell>Rol</TableCell><TableCell>Güvenlik</TableCell><TableCell>Son giriş</TableCell><TableCell /></TableRow></TableHead>
              <TableBody>
                {data.map((u) => (
                  <TableRow key={u.id} sx={{ opacity: u.isActive ? 1 : 0.5 }}>
                    <TableCell sx={{ fontWeight: 500 }}>{u.fullName}{u.title && <Typography variant="caption" display="block" color="text.secondary">{u.title}</Typography>}</TableCell>
                    <TableCell>{u.userName}</TableCell>
                    <TableCell>{roleLabel[u.role]}{u.canCountersign && <Chip size="small" label="İmza yetkili" color="error" variant="outlined" sx={{ ml: 1 }} />}</TableCell>
                    <TableCell><Stack direction="row" spacing={0.5}>{u.twoFactorEnabled ? <Chip size="small" color="success" label="2FA açık" /> : <Chip size="small" label="2FA kapalı" />}{u.lockoutEnd && new Date(u.lockoutEnd) > new Date() && <Chip size="small" color="error" label="Kilitli" />}</Stack></TableCell>
                    <TableCell>{dt(u.lastLoginAt)}</TableCell>
                    <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                      {u.lockoutEnd && new Date(u.lockoutEnd) > new Date() && <Button size="small" onClick={async () => { await api.post(`/users/${u.id}/unlock`); notify('Kilit açıldı'); reload() }}>Kilidi aç</Button>}
                      <Button size="small" onClick={() => setEdit(u)}>Düzenle</Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </Box>
        )}
      </Card>
      {edit && <UserDialog user={edit === 'new' ? null : edit} platform={platform} base={base} onClose={(s) => { setEdit(null); if (s) reload() }} />}
    </>
  )
}

function UserDialog({ user, platform, base, onClose }: { user: User | null; platform: boolean; base: string; onClose: (saved?: boolean) => void }) {
  const notify = useNotify()
  const roles: Role[] = platform ? ['PlatformAdmin'] : ['Owner', 'HrManager', 'Viewer']
  const [f, setF] = useState({ userName: user?.userName ?? '', fullName: user?.fullName ?? '', phone: user?.phone ?? '', title: user?.title ?? '', nationalId: '', role: user?.role ?? roles[roles.length - 1], canCountersign: user?.canCountersign ?? false, isActive: user?.isActive ?? true, password: '' })
  const [pw, setPw] = useState('')
  const [error, setError] = useState('')
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement>) => setF({ ...f, [k]: e.target.value })
  const save = async () => {
    try {
      if (user) await api.put(`/users/${user.id}`, { ...f, nationalId: f.nationalId || null })
      else await api.post(base, { ...f, nationalId: f.nationalId || null })
      if (user && pw) await api.post(`/users/${user.id}/password`, { newPassword: pw })
      notify('Kaydedildi'); onClose(true)
    } catch (e) { setError(errText(e)) }
  }
  return (
    <Dialog open onClose={() => onClose()} fullWidth maxWidth="sm">
      <DialogTitle>{user ? 'Kullanıcıyı düzenle' : 'Yeni kullanıcı'}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <TextField id="u-email" label="E-posta (giriş adı)" value={f.userName} onChange={set('userName')} disabled={!!user} />
          <TextField id="u-name" label="Ad soyad" value={f.fullName} onChange={set('fullName')} />
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField id="u-title" label="Unvan" value={f.title} onChange={set('title')} helperText="Karşı imzada görünür" />
            <TextField id="u-phone" label="Cep telefonu" value={f.phone} onChange={set('phone')} helperText="Mobil imza bu numaraya gider" />
          </Stack>
          {!platform && <TextField id="u-tc" label="T.C. kimlik no" value={f.nationalId} onChange={(e) => setF({ ...f, nationalId: e.target.value.replace(/\D/g, '').slice(0, 11) })}
            helperText={user?.hasNationalId ? 'Kayıtlı. Değiştirmek için yeni numarayı girin.' : 'Mobil imza / e-imza ile karşı imza için gerekli'} />}
          <TextField id="u-role" select label="Rol" value={f.role} onChange={set('role')}>{roles.map((r) => <MenuItem key={r} value={r}>{roleLabel[r]}</MenuItem>)}</TextField>
          {!platform && <FormControlLabel control={<Checkbox checked={f.canCountersign} onChange={(e) => setF({ ...f, canCountersign: e.target.checked })} />} label="İşveren adına imza yetkisi (karşı imza)" />}
          {user ? (
            <>
              <FormControlLabel control={<Switch checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} />} label="Hesap etkin" />
              <TextField id="u-newpw" label="Yeni şifre (isteğe bağlı)" type="password" value={pw} onChange={(e) => setPw(e.target.value)} helperText="Girerseniz kullanıcı ilk girişte değiştirmek zorunda kalır" autoComplete="new-password" />
            </>
          ) : <TextField id="u-pw" label="Geçici şifre" type="password" value={f.password} onChange={set('password')} helperText="En az 10 karakter, harf ve rakam. İlk girişte değiştirilir." autoComplete="new-password" />}
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions><Button onClick={() => onClose()}>Vazgeç</Button><Button variant="contained" onClick={save}>Kaydet</Button></DialogActions>
    </Dialog>
  )
}
