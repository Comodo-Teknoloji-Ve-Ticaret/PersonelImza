import { Button, Container, Typography } from '@mui/material'
import { Link } from 'react-router-dom'

export function NotFoundPage() {
  return (
    <Container maxWidth="sm" sx={{ py: 12, textAlign: 'center' }}>
      <Typography variant="h1" sx={{ fontSize: 40 }}>Sayfa bulunamadı</Typography>
      <Typography color="text.secondary" sx={{ mt: 2 }}>Aradığınız sayfa taşınmış veya hiç olmamış olabilir.</Typography>
      <Button component={Link} to="/" variant="contained" sx={{ mt: 4 }}>Ana sayfaya dön</Button>
    </Container>
  )
}
