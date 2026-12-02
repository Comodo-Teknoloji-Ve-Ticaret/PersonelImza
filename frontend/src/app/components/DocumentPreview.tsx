import { Box, Stack, Typography } from '@mui/material'
import { colors } from '../../theme'

/** Belge metnini (## başlık, paragraflar, ---sayfa--- ayırıcı) kâğıt görünümünde gösterir. */
export function DocumentPreview({ content }: { content: string }) {
  const pages = content.split(/\n\s*---sayfa---\s*\n?/)
  return (
    <Stack spacing={2}>
      {pages.map((page, i) => (
        <Box key={i} sx={{ bgcolor: '#fff', border: `1px solid ${colors.line}`, borderRadius: 1, p: { xs: 2, md: 3 }, boxShadow: '0 1px 2px rgba(0,0,0,0.04)' }}>
          {pages.length > 1 && <Typography variant="caption" sx={{ fontFamily: 'monospace', color: 'text.secondary' }}>Sayfa {i + 1}/{pages.length}</Typography>}
          {page.split(/\n\s*\n/).map((block, j) => {
            const t = block.trim()
            if (!t) return null
            if (t.startsWith('## ')) {
              const [h, ...rest] = t.split('\n')
              return <Box key={j} sx={{ mt: 2 }}><Typography sx={{ fontWeight: 700 }}>{h.slice(3)}</Typography>{rest.length > 0 && <Typography sx={{ mt: 0.5, lineHeight: 1.7 }}>{rest.join(' ')}</Typography>}</Box>
            }
            return <Typography key={j} sx={{ mt: 1.5, lineHeight: 1.7 }}>{t.replace(/\n/g, ' ')}</Typography>
          })}
        </Box>
      ))}
    </Stack>
  )
}
