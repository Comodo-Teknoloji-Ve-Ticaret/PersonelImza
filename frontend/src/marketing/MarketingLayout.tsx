import { Box, Button, Container, Divider, Drawer, IconButton, Link as MuiLink, Stack, Typography } from '@mui/material'
import MenuIcon from '@mui/icons-material/Menu'
import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom'
import { brand, guides, nav, seoFor } from '../site/config'
import { colors } from '../theme'

export function Logo({ light = false }: { light?: boolean }) {
  return (
    <Stack direction="row" alignItems="center" spacing={1.2} component={Link} to="/" sx={{ textDecoration: 'none', color: light ? '#fff' : colors.ink }} aria-label={`${brand.name} ana sayfa`}>
      <Box component="svg" viewBox="0 0 64 64" sx={{ width: 32, height: 32, flex: 'none' }} aria-hidden>
        <rect width="64" height="64" rx="14" fill={light ? '#fff' : colors.ink} />
        <circle cx="32" cy="32" r="19" fill="none" stroke={colors.seal} strokeWidth="4" />
        <path d="M22 33l7 7 14-15" fill="none" stroke={light ? colors.ink : '#fff'} strokeWidth="5" strokeLinecap="round" strokeLinejoin="round" />
      </Box>
      <Typography component="span" sx={{ fontFamily: 'Manrope', fontWeight: 800, fontSize: { xs: 17, sm: 19 }, letterSpacing: '-0.01em', whiteSpace: 'nowrap' }}>{brand.name}</Typography>
    </Stack>
  )
}

/** İstemci tarafı gezinmede başlık ve açıklamayı günceller (ilk yüklemede önceden üretilmiş HTML'de zaten vardır). */
function useSeo() {
  const { pathname } = useLocation()
  useEffect(() => {
    const seo = seoFor(pathname)
    if (seo) {
      document.title = seo.title
      document.querySelector('meta[name="description"]')?.setAttribute('content', seo.description)
    }
    window.scrollTo(0, 0)
  }, [pathname])
}

export function MarketingLayout() {
  useSeo()
  const [open, setOpen] = useState(false)
  const linkSx = { color: colors.inkSoft, fontWeight: 500, fontSize: 15, textDecoration: 'none', '&.active': { color: colors.seal } }
  return (
    <Box sx={{ minHeight: '100vh', display: 'flex', flexDirection: 'column', bgcolor: '#fff' }}>
      <Box component="header" sx={{ position: 'sticky', top: 0, zIndex: 10, bgcolor: 'rgba(255,255,255,0.94)', backdropFilter: 'blur(8px)', borderBottom: `1px solid ${colors.line}` }}>
        <Container maxWidth="lg" sx={{ display: 'flex', alignItems: 'center', gap: { xs: 1, sm: 3 }, py: 1.5 }}>
          <Logo />
          <Stack component="nav" aria-label="Ana menü" direction="row" spacing={3} sx={{ ml: 4, display: { xs: 'none', md: 'flex' } }}>
            {nav.map((n) => <MuiLink key={n.to} component={NavLink} to={n.to} sx={linkSx}>{n.label}</MuiLink>)}
          </Stack>
          <Box sx={{ flex: 1 }} />
          <Button component={Link} to="/panel" color="primary" sx={{ display: { xs: 'none', sm: 'inline-flex' } }}>Giriş</Button>
          <Button component={Link} to="/demo" variant="contained" color="secondary" sx={{ whiteSpace: 'nowrap', px: { xs: 1.5, sm: 2 } }}>
            <Box component="span" sx={{ display: { xs: 'none', sm: 'inline' } }}>Ücretsiz deneyin</Box>
            <Box component="span" sx={{ display: { xs: 'inline', sm: 'none' } }}>Deneyin</Box>
          </Button>
          <IconButton aria-label="Menüyü aç" onClick={() => setOpen(true)} sx={{ display: { md: 'none' } }}><MenuIcon /></IconButton>
        </Container>
      </Box>
      <Drawer anchor="right" open={open} onClose={() => setOpen(false)}>
        <Stack sx={{ width: 260, p: 3 }} spacing={2} component="nav" aria-label="Mobil menü">
          {nav.map((n) => <MuiLink key={n.to} component={NavLink} to={n.to} onClick={() => setOpen(false)} sx={{ ...linkSx, fontSize: 17 }}>{n.label}</MuiLink>)}
          <Divider />
          <MuiLink component={Link} to="/panel" sx={{ ...linkSx, fontSize: 17 }}>Panele giriş</MuiLink>
        </Stack>
      </Drawer>

      <Box component="main" sx={{ flex: 1 }}><Outlet /></Box>

      <Box component="footer" sx={{ bgcolor: colors.ink, color: 'rgba(255,255,255,0.78)', mt: 0 }}>
        <Container maxWidth="lg" sx={{ py: 6, display: 'grid', gap: 4, gridTemplateColumns: { xs: '1fr', md: '2fr 1fr 1fr 1fr' } }}>
          <Stack spacing={1.5}>
            <Logo light />
            <Typography variant="body2" sx={{ maxWidth: 340 }}>{brand.tagline} İşe giriş evraklarını SMS doğrulamalı onay, mobil imza ve e-imzayla tamamlayın.</Typography>
            <Typography variant="body2">{brand.email} · {brand.phone}</Typography>
          </Stack>
          <FooterCol title="Ürün" links={[['/ozellikler', 'Özellikler'], ['/e-imza', 'E-imza süreci'], ['/fiyatlar', 'Fiyatlar'], ['/demo', 'Demo talebi']]} />
          <FooterCol title="Rehber" links={guides.map((g) => [`/rehber/${g.slug}`, g.title.split(':')[0].split('?')[0]] as [string, string])} />
          <FooterCol title="Kurumsal" links={[['/sss', 'Sık sorulan sorular'], ['/kvkk', 'KVKK aydınlatma metni'], ['/panel', 'Panele giriş']]} />
        </Container>
        <Container maxWidth="lg" sx={{ py: 2.5, borderTop: '1px solid rgba(255,255,255,0.12)' }}>
          <Typography variant="caption">© {new Date().getFullYear()} {brand.legalName}. Bu sitedeki bilgiler genel bilgilendirme amaçlıdır, hukuki görüş değildir.</Typography>
        </Container>
      </Box>
    </Box>
  )
}

function FooterCol({ title, links }: { title: string; links: [string, string][] }) {
  return (
    <Stack spacing={1}>
      <Typography variant="overline" sx={{ color: '#fff' }}>{title}</Typography>
      {links.map(([to, label]) => (
        <MuiLink key={to} component={Link} to={to} underline="hover" sx={{ color: 'inherit', fontSize: 14 }}>{label}</MuiLink>
      ))}
    </Stack>
  )
}
