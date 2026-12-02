import { Alert, Box, Button, Card, CardContent, Checkbox, Chip, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, IconButton, List, ListItem, ListItemText, Stack, Switch, TextField, Typography } from '@mui/material'
import UpIcon from '@mui/icons-material/ArrowUpward'
import DownIcon from '@mui/icons-material/ArrowDownward'
import { useState } from 'react'
import { api } from '../../api/client'
import type { Package, TemplateItem } from '../../api/types'
import { useAuth } from '../auth'
import { Loading } from '../components/Loading'
import { EmptyState, errText, MethodChip, PageHeader, useLoad, useNotify } from '../components/ui'

export default function PackagesPage() {
  const { can } = useAuth()
  const write = can('Owner', 'HrManager')
  const { data, error, reload } = useLoad(() => api.get<Package[]>('/packages'))
  const [edit, setEdit] = useState<Package | 'new' | null>(null)
  return (
    <>
      <PageHeader title="Evrak setleri" subtitle="Personele birlikte gönderilen belge grupları"
        actions={write && <Button variant="contained" color="secondary" onClick={() => setEdit('new')}>Yeni set</Button>} />
      {error && <Alert severity="error">{error}</Alert>}
      {!data ? <Loading /> : data.length === 0 ? <Card><EmptyState title="Set yok" text="Belgeleri gruplayıp bir set oluşturun." /></Card> : (
        <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
          {data.map((p) => (
            <Card key={p.id} sx={{ opacity: p.isActive ? 1 : 0.55 }}>
              <CardContent>
                <Stack direction="row" justifyContent="space-between" alignItems="flex-start" spacing={1}>
                  <Box>
                    <Typography variant="h6" component="h2">{p.name}</Typography>
                    <Typography variant="body2" color="text.secondary">{p.items.length} belge · {p.pageCount} sayfa{p.description ? ` · ${p.description}` : ''}</Typography>
                  </Box>
                  <Stack direction="row" spacing={1}>{p.isDefault && <Chip size="small" color="secondary" label="Varsayılan" />}{!p.isActive && <Chip size="small" label="Pasif" />}</Stack>
                </Stack>
                <Stack spacing={0.6} sx={{ mt: 2 }}>
                  {p.items.map((i) => <Stack key={i.templateId} direction="row" spacing={1} alignItems="center"><Typography variant="body2" sx={{ fontFamily: 'monospace', color: 'text.secondary', minWidth: 56 }}>{i.code}</Typography><Typography variant="body2" sx={{ flex: 1 }}>{i.title}</Typography><MethodChip method={i.method} /></Stack>)}
                </Stack>
                {write && <Button sx={{ mt: 2 }} onClick={() => setEdit(p)}>Düzenle</Button>}
              </CardContent>
            </Card>
          ))}
        </Box>
      )}
      {edit && <PackageDialog pkg={edit === 'new' ? null : edit} onClose={(saved) => { setEdit(null); if (saved) reload() }} />}
    </>
  )
}

function PackageDialog({ pkg, onClose }: { pkg: Package | null; onClose: (saved?: boolean) => void }) {
  const notify = useNotify()
  const templates = useLoad(() => api.get<TemplateItem[]>('/templates'))
  const [name, setName] = useState(pkg?.name ?? '')
  const [description, setDescription] = useState(pkg?.description ?? '')
  const [isDefault, setIsDefault] = useState(pkg?.isDefault ?? false)
  const [isActive, setIsActive] = useState(pkg?.isActive ?? true)
  const [ids, setIds] = useState<string[]>(pkg?.items.map((i) => i.templateId) ?? [])
  const [error, setError] = useState('')
  const byId = new Map(templates.data?.map((t) => [t.id, t]))
  const move = (i: number, dir: -1 | 1) => { const n = [...ids]; [n[i], n[i + dir]] = [n[i + dir], n[i]]; setIds(n) }
  const save = async () => {
    try {
      const body = { name, description, isDefault, isActive, templateIds: ids }
      if (pkg) await api.put(`/packages/${pkg.id}`, body); else await api.post('/packages', body)
      notify('Set kaydedildi'); onClose(true)
    } catch (e) { setError(errText(e)) }
  }
  return (
    <Dialog open onClose={() => onClose()} fullWidth maxWidth="md">
      <DialogTitle>{pkg ? 'Seti düzenle' : 'Yeni evrak seti'}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <TextField id="pk-name" label="Set adı" value={name} onChange={(e) => setName(e.target.value)} />
          <TextField id="pk-desc" label="Açıklama" value={description} onChange={(e) => setDescription(e.target.value)} />
          <Stack direction="row" spacing={2}>
            <FormControlLabel control={<Switch checked={isDefault} onChange={(e) => setIsDefault(e.target.checked)} />} label="Varsayılan set" />
            <FormControlLabel control={<Switch checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />} label="Etkin" />
          </Stack>
          {!templates.data ? <Loading /> : (
            <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
              <Box>
                <Typography variant="subtitle2">Belgeler</Typography>
                <List dense>
                  {templates.data.map((t) => (
                    <ListItem key={t.id} disablePadding>
                      <FormControlLabel sx={{ width: '100%' }} control={<Checkbox checked={ids.includes(t.id)} onChange={(e) => setIds(e.target.checked ? [...ids, t.id] : ids.filter((x) => x !== t.id))} />}
                        label={<Typography variant="body2">{t.code} · {t.title}</Typography>} />
                    </ListItem>
                  ))}
                </List>
              </Box>
              <Box>
                <Typography variant="subtitle2">Personelin göreceği sıra</Typography>
                <List dense>
                  {ids.map((id, i) => (
                    <ListItem key={id} secondaryAction={<>
                      <IconButton size="small" disabled={i === 0} onClick={() => move(i, -1)} aria-label="Yukarı"><UpIcon fontSize="small" /></IconButton>
                      <IconButton size="small" disabled={i === ids.length - 1} onClick={() => move(i, 1)} aria-label="Aşağı"><DownIcon fontSize="small" /></IconButton>
                    </>}>
                      <ListItemText primary={`${i + 1}. ${byId.get(id)?.title ?? '…'}`} />
                    </ListItem>
                  ))}
                </List>
              </Box>
            </Box>
          )}
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions><Button onClick={() => onClose()}>Vazgeç</Button><Button variant="contained" onClick={save}>Kaydet</Button></DialogActions>
    </Dialog>
  )
}
