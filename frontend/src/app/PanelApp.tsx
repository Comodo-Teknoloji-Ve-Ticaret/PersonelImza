import { AppBar, Box, Divider, Drawer, IconButton, List, ListItemButton, ListItemIcon, ListItemText, ListSubheader, Menu, MenuItem, Toolbar, Typography } from '@mui/material'
import MenuIcon from '@mui/icons-material/Menu'
import DashboardIcon from '@mui/icons-material/SpaceDashboardOutlined'
import PeopleIcon from '@mui/icons-material/PeopleAltOutlined'
import SendIcon from '@mui/icons-material/SendOutlined'
import DescriptionIcon from '@mui/icons-material/DescriptionOutlined'
import FolderIcon from '@mui/icons-material/FolderCopyOutlined'
import AdminIcon from '@mui/icons-material/AdminPanelSettingsOutlined'
import BusinessIcon from '@mui/icons-material/BusinessOutlined'
import HistoryIcon from '@mui/icons-material/HistoryOutlined'
import SmsIcon from '@mui/icons-material/SmsOutlined'
import ApartmentIcon from '@mui/icons-material/ApartmentOutlined'
import LeadIcon from '@mui/icons-material/CampaignOutlined'
import SettingsIcon from '@mui/icons-material/SettingsOutlined'
import AccountIcon from '@mui/icons-material/AccountCircleOutlined'
import ReportIcon from '@mui/icons-material/AssessmentOutlined'
import { lazy, Suspense, useEffect, useState, type ReactElement } from 'react'
import { Navigate, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import type { Role } from '../api/types'
import { colors } from '../theme'
import { AuthProvider, useAuth } from './auth'
import { Loading } from './components/Loading'
import { NotifierProvider, roleLabel } from './components/ui'
import { LoginPage } from './pages/LoginPage'

const DashboardPage = lazy(() => import('./pages/DashboardPage'))
const EmployeesPage = lazy(() => import('./pages/EmployeesPage'))
const ProcessesPage = lazy(() => import('./pages/ProcessesPage'))
const ProcessDetailPage = lazy(() => import('./pages/ProcessDetailPage'))
const TemplatesPage = lazy(() => import('./pages/TemplatesPage'))
const TemplateEditorPage = lazy(() => import('./pages/TemplateEditorPage'))
const PackagesPage = lazy(() => import('./pages/PackagesPage'))
const UsersPage = lazy(() => import('./pages/UsersPage'))
const CompanyPage = lazy(() => import('./pages/CompanyPage'))
const AuditPage = lazy(() => import('./pages/AuditPage'))
const ReportsPage = lazy(() => import('./pages/ReportsPage'))
const MessagesPage = lazy(() => import('./pages/MessagesPage'))
const ProfilePage = lazy(() => import('./pages/ProfilePage'))
const CompaniesPage = lazy(() => import('./platform/CompaniesPage'))
const LeadsPage = lazy(() => import('./platform/LeadsPage'))
const SettingsPage = lazy(() => import('./platform/SettingsPage'))

const DRAWER = 248

export default function PanelApp() {
  useEffect(() => {
    // Panel arama motorlarına kapalı
    let m = document.querySelector('meta[name="robots"]')
    if (!m) { m = document.createElement('meta'); m.setAttribute('name', 'robots'); document.head.appendChild(m) }
    m.setAttribute('content', 'noindex,nofollow')
  }, [])
  return (
    <NotifierProvider>
      <AuthProvider>
        <Routes>
          <Route path="giris" element={<LoginPage />} />
          <Route element={<RequireAuth><Shell /></RequireAuth>}>
            <Route index element={<Home />} />
            <Route path="personel" element={<Company><EmployeesPage /></Company>} />
            <Route path="surecler" element={<Company><ProcessesPage /></Company>} />
            <Route path="surecler/:id" element={<Company><ProcessDetailPage /></Company>} />
            <Route path="belgeler" element={<Company><TemplatesPage /></Company>} />
            <Route path="belgeler/yeni" element={<Company roles={['Owner', 'HrManager']}><TemplateEditorPage /></Company>} />
            <Route path="belgeler/:id" element={<Company><TemplateEditorPage /></Company>} />
            <Route path="setler" element={<Company><PackagesPage /></Company>} />
            <Route path="kullanicilar" element={<Company roles={['Owner', 'PlatformAdmin']}><UsersPage /></Company>} />
            <Route path="raporlar" element={<Company><ReportsPage /></Company>} />
            <Route path="sirket" element={<Company><CompanyPage /></Company>} />
            <Route path="kayitlar" element={<Company roles={['Owner', 'PlatformAdmin']}><AuditPage /></Company>} />
            <Route path="mesajlar" element={<Company roles={['Owner', 'HrManager', 'Viewer', 'PlatformAdmin']}><MessagesPage /></Company>} />
            <Route path="profil" element={<Lazy><ProfilePage /></Lazy>} />
            <Route path="platform/sirketler" element={<Company roles={['PlatformAdmin']}><CompaniesPage /></Company>} />
            <Route path="platform/talepler" element={<Company roles={['PlatformAdmin']}><LeadsPage /></Company>} />
            <Route path="platform/ayarlar" element={<Company roles={['PlatformAdmin']}><SettingsPage /></Company>} />
            <Route path="*" element={<Navigate to="/panel" replace />} />
          </Route>
        </Routes>
      </AuthProvider>
    </NotifierProvider>
  )
}

function Lazy({ children }: { children: ReactElement }) {
  return <Suspense fallback={<Loading />}>{children}</Suspense>
}

/** Rol kontrolü (asıl kontrol sunucuda; burada yalnız görünüm). */
function Company({ children, roles = ['Owner', 'HrManager', 'Viewer'] }: { children: ReactElement; roles?: Role[] }) {
  const { can } = useAuth()
  if (!can(...roles)) return <Navigate to="/panel" replace />
  return <Lazy>{children}</Lazy>
}

function Home() {
  const { user } = useAuth()
  if (user?.role === 'PlatformAdmin') return <Navigate to="/panel/platform/sirketler" replace />
  return <Lazy><DashboardPage /></Lazy>
}

function RequireAuth({ children }: { children: ReactElement }) {
  const { user, ready } = useAuth()
  const loc = useLocation()
  if (!ready) return <Loading full />
  if (!user) return <Navigate to="/panel/giris" replace state={{ from: loc.pathname }} />
  if (user.mustChangePassword && !loc.pathname.endsWith('/profil')) return <Navigate to="/panel/profil" replace />
  return children
}

type NavItem = { to: string; label: string; icon: ReactElement; roles: Role[] }
const company: NavItem[] = [
  { to: '/panel', label: 'Özet', icon: <DashboardIcon />, roles: ['Owner', 'HrManager', 'Viewer'] },
  { to: '/panel/surecler', label: 'İmza süreçleri', icon: <SendIcon />, roles: ['Owner', 'HrManager', 'Viewer'] },
  { to: '/panel/personel', label: 'Personel', icon: <PeopleIcon />, roles: ['Owner', 'HrManager', 'Viewer'] },
  { to: '/panel/belgeler', label: 'Belgeler', icon: <DescriptionIcon />, roles: ['Owner', 'HrManager', 'Viewer'] },
  { to: '/panel/setler', label: 'Evrak setleri', icon: <FolderIcon />, roles: ['Owner', 'HrManager', 'Viewer'] },
  { to: '/panel/raporlar', label: 'Raporlar', icon: <ReportIcon />, roles: ['Owner', 'HrManager', 'Viewer'] },
]
const admin: NavItem[] = [
  { to: '/panel/kullanicilar', label: 'Kullanıcılar', icon: <AdminIcon />, roles: ['Owner', 'PlatformAdmin'] },
  { to: '/panel/sirket', label: 'Şirket bilgileri', icon: <BusinessIcon />, roles: ['Owner', 'HrManager', 'Viewer'] },
  { to: '/panel/mesajlar', label: 'Giden mesajlar', icon: <SmsIcon />, roles: ['Owner', 'HrManager', 'Viewer', 'PlatformAdmin'] },
  { to: '/panel/kayitlar', label: 'Denetim kaydı', icon: <HistoryIcon />, roles: ['Owner', 'PlatformAdmin'] },
]
const platform: NavItem[] = [
  { to: '/panel/platform/sirketler', label: 'Müşteri şirketler', icon: <ApartmentIcon />, roles: ['PlatformAdmin'] },
  { to: '/panel/platform/talepler', label: 'Demo talepleri', icon: <LeadIcon />, roles: ['PlatformAdmin'] },
  { to: '/panel/platform/ayarlar', label: 'Entegrasyonlar', icon: <SettingsIcon />, roles: ['PlatformAdmin'] },
]

function Shell() {
  const { user, logout, can } = useAuth()
  const nav = useNavigate()
  const [mobileOpen, setMobileOpen] = useState(false)
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)
  const section = (title: string, items: NavItem[]) => {
    const visible = items.filter((i) => can(...i.roles))
    if (!visible.length) return null
    return (
      <List dense subheader={<ListSubheader sx={{ bgcolor: 'transparent', color: 'rgba(255,255,255,0.5)', lineHeight: '32px' }}>{title}</ListSubheader>}>
        {visible.map((i) => (
          <ListItemButton key={i.to} component={NavLink} to={i.to} end={i.to === '/panel'} onClick={() => setMobileOpen(false)}
            sx={{ mx: 1, borderRadius: 1.5, color: 'rgba(255,255,255,0.82)', '&.active': { bgcolor: 'rgba(255,255,255,0.12)', color: '#fff' } }}>
            <ListItemIcon sx={{ color: 'inherit', minWidth: 36 }}>{i.icon}</ListItemIcon>
            <ListItemText primary={i.label} />
          </ListItemButton>
        ))}
      </List>
    )
  }
  const drawer = (
    <Box sx={{ height: '100%', bgcolor: colors.ink, color: '#fff', display: 'flex', flexDirection: 'column' }}>
      <Toolbar sx={{ gap: 1 }}>
        <Box component="svg" viewBox="0 0 64 64" sx={{ width: 28, height: 28 }} aria-hidden>
          <rect width="64" height="64" rx="14" fill="#fff" /><circle cx="32" cy="32" r="19" fill="none" stroke={colors.seal} strokeWidth="4" />
          <path d="M22 33l7 7 14-15" fill="none" stroke={colors.ink} strokeWidth="5" strokeLinecap="round" strokeLinejoin="round" />
        </Box>
        <Typography sx={{ fontFamily: 'Manrope', fontWeight: 800 }}>Personel İmza</Typography>
      </Toolbar>
      <Divider sx={{ borderColor: 'rgba(255,255,255,0.1)' }} />
      <Box sx={{ flex: 1, overflow: 'auto' }}>
        {user?.role !== 'PlatformAdmin' && section('İşe giriş', company)}
        {section('Yönetim', admin)}
        {section('Platform', platform)}
      </Box>
    </Box>
  )
  return (
    <Box sx={{ display: 'flex', minHeight: '100vh' }}>
      <AppBar position="fixed" color="inherit" elevation={0} sx={{ width: { md: `calc(100% - ${DRAWER}px)` }, ml: { md: `${DRAWER}px` }, borderBottom: `1px solid ${colors.line}`, bgcolor: '#fff' }}>
        <Toolbar sx={{ gap: 1 }}>
          <IconButton aria-label="Menüyü aç" onClick={() => setMobileOpen(true)} sx={{ display: { md: 'none' } }}><MenuIcon /></IconButton>
          <Typography sx={{ fontWeight: 600, flex: 1, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{user?.companyName ?? 'Platform yönetimi'}</Typography>
          <IconButton aria-label="Hesap menüsü" onClick={(e) => setAnchor(e.currentTarget)}><AccountIcon /></IconButton>
          <Menu anchorEl={anchor} open={!!anchor} onClose={() => setAnchor(null)}>
            <Box sx={{ px: 2, py: 1 }}>
              <Typography sx={{ fontWeight: 600 }}>{user?.fullName}</Typography>
              <Typography variant="body2" color="text.secondary">{user ? roleLabel[user.role] : ''}</Typography>
            </Box>
            <Divider />
            <MenuItem onClick={() => { setAnchor(null); nav('/panel/profil') }}>Profil ve güvenlik</MenuItem>
            <MenuItem onClick={async () => { setAnchor(null); await logout(); nav('/panel/giris') }}>Çıkış yap</MenuItem>
          </Menu>
        </Toolbar>
      </AppBar>
      <Box component="nav" sx={{ width: { md: DRAWER }, flexShrink: { md: 0 } }} aria-label="Panel menüsü">
        <Drawer variant="temporary" open={mobileOpen} onClose={() => setMobileOpen(false)} sx={{ display: { xs: 'block', md: 'none' }, '& .MuiDrawer-paper': { width: DRAWER } }}>{drawer}</Drawer>
        <Drawer variant="permanent" open sx={{ display: { xs: 'none', md: 'block' }, '& .MuiDrawer-paper': { width: DRAWER, border: 0 } }}>{drawer}</Drawer>
      </Box>
      <Box component="main" sx={{ flex: 1, minWidth: 0, p: { xs: 2, md: 4 }, mt: 8, bgcolor: 'background.default' }}>
        <Outlet />
      </Box>
    </Box>
  )
}
