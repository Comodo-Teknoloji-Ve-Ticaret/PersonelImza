import { Box, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material'
import type { ReactNode } from 'react'
import { colors } from '../../theme'

/** [[Etiket]] alanlarını personelin dolduracağı boşluk olarak gösterir. */
function inline(text: string): ReactNode[] {
  return text.split(/(\[\[[^\]]+\]\])/g).map((part, i) => {
    const m = part.match(/^\[\[([^|=\]]+)/)
    if (!m) return part
    return <Box key={i} component="span" sx={{ display: 'inline-block', px: 0.75, mx: 0.25, borderBottom: `1.5px dashed ${colors.amber}`, bgcolor: colors.amberSoft, color: 'text.secondary', fontSize: '0.92em', borderRadius: 0.5 }}>{m[1].trim()}</Box>
  })
}

function TableBlock({ lines }: { lines: string[] }) {
  const rows = lines.map((l) => l.trim().replace(/^\||\|$/g, '').split('|').map((c) => c.trim()))
  const [head, ...body] = rows
  return (
    <Box sx={{ overflowX: 'auto', mt: 1.5 }}>
      <Table size="small" sx={{ '& td, & th': { border: `1px solid ${colors.line}`, fontSize: 13, verticalAlign: 'top', px: 1, py: 0.75 } }}>
        <TableHead><TableRow>{head.map((c, i) => <TableCell key={i} sx={{ fontWeight: 700, bgcolor: '#EEF2F5' }}>{inline(c)}</TableCell>)}</TableRow></TableHead>
        <TableBody>{body.map((r, i) => <TableRow key={i}>{r.map((c, j) => <TableCell key={j}>{inline(c)}</TableCell>)}</TableRow>)}</TableBody>
      </Table>
    </Box>
  )
}

/** Belge metnini (## başlık, paragraflar, | tablo |, ---sayfa--- ayırıcı) kâğıt görünümünde gösterir. */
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
            const lines = t.split('\n')
            if (lines.every((l) => l.trim().startsWith('|'))) return <TableBlock key={j} lines={lines} />
            if (t.startsWith('## ')) {
              const [h, ...rest] = lines
              return <Box key={j} sx={{ mt: 2 }}><Typography sx={{ fontWeight: 700 }}>{inline(h.slice(3))}</Typography>{rest.length > 0 && <Typography sx={{ mt: 0.5, lineHeight: 1.7, whiteSpace: 'pre-line' }}>{inline(rest.join('\n'))}</Typography>}</Box>
            }
            return <Typography key={j} sx={{ mt: 1.5, lineHeight: 1.7, whiteSpace: 'pre-line' }}>{inline(t)}</Typography>
          })}
        </Box>
      ))}
    </Stack>
  )
}
