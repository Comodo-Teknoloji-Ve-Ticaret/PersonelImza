import { Box, CircularProgress } from '@mui/material'

export function Loading({ full = false }: { full?: boolean }) {
  return (
    <Box sx={{ display: 'grid', placeItems: 'center', minHeight: full ? '100vh' : 200 }} role="status" aria-label="Yükleniyor">
      <CircularProgress color="secondary" />
    </Box>
  )
}
