import { Box, Breadcrumbs, Card, CardActionArea, CardContent, Container, Link as MuiLink, Typography } from '@mui/material'
import { Link, useParams } from 'react-router-dom'
import { guides } from '../../site/config'
import { CtaBand, PageHero, Section } from '../components/Blocks'
import { NotFoundPage } from './NotFoundPage'

export function GuidesPage() {
  return (
    <>
      <PageHero eyebrow="Rehber" title="İK için kısa rehberler" intro="İşe giriş evrakları, elektronik imza ve mobil imza hakkında bilmeniz gerekenler, kısa ve kaynaklı." />
      <Section title="Yazılar">
        <Box sx={{ display: 'grid', gap: 2.5, gridTemplateColumns: { xs: '1fr', md: 'repeat(3, 1fr)' } }}>
          {guides.map((g) => (
            <Card key={g.slug}>
              <CardActionArea component={Link} to={`/rehber/${g.slug}`} sx={{ height: '100%' }}>
                <CardContent sx={{ p: 3 }}>
                  <Typography variant="h6" component="h3">{g.title}</Typography>
                  <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>{g.description}</Typography>
                </CardContent>
              </CardActionArea>
            </Card>
          ))}
        </Box>
      </Section>
    </>
  )
}

export function GuidePage() {
  const { slug } = useParams()
  const g = guides.find((x) => x.slug === slug)
  if (!g) return <NotFoundPage />
  return (
    <>
      <Container component="article" maxWidth="md" sx={{ py: { xs: 5, md: 8 } }}>
        <Breadcrumbs sx={{ mb: 3 }} aria-label="Konum">
          <MuiLink component={Link} to="/" underline="hover" color="inherit">Ana sayfa</MuiLink>
          <MuiLink component={Link} to="/rehber" underline="hover" color="inherit">Rehber</MuiLink>
          <Typography color="text.primary" sx={{ maxWidth: 260, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{g.title}</Typography>
        </Breadcrumbs>
        <Typography variant="h1" sx={{ fontSize: { xs: 30, md: 42 }, textWrap: 'balance' }}>{g.title}</Typography>
        <Typography color="text.secondary" sx={{ mt: 1.5 }}>Güncelleme: <time dateTime={g.updated}>{new Date(g.updated).toLocaleDateString('tr-TR', { day: 'numeric', month: 'long', year: 'numeric' })}</time></Typography>
        {g.sections.map((s) => (
          <Box component="section" key={s.h} sx={{ mt: 4 }}>
            <Typography variant="h2" sx={{ fontSize: 24 }}>{s.h}</Typography>
            {s.p.map((p) => <Typography key={p} sx={{ mt: 1.5, fontSize: 17, lineHeight: 1.75 }}>{p}</Typography>)}
          </Box>
        ))}
        <Typography variant="body2" color="text.secondary" sx={{ mt: 5, borderTop: 1, borderColor: 'divider', pt: 2 }}>
          Bu yazı genel bilgilendirme amaçlıdır, hukuki görüş değildir. Kendi durumunuz için iş hukukçunuza danışın.
        </Typography>
      </Container>
      <CtaBand />
    </>
  )
}
