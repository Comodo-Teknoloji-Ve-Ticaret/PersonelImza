import { Alert, Box, LinearProgress, Stack, Typography } from '@mui/material'
import { useEffect, useRef, useState } from 'react'
import { colors } from '../../theme'

/**
 * PDF'i tarayıcıda sayfa sayfa çizer (pdf.js). Telefon genişliğine sığar; metin seçilemez, sadece okunur.
 * `load` PDF baytlarını getirir (yetkili istekle). Kütüphane yalnız bu bileşen açılınca yüklenir.
 */
export function PdfViewer({ load, onRendered }: { load: () => Promise<Blob>; onRendered?: (pages: number) => void }) {
  const host = useRef<HTMLDivElement>(null)
  const [pages, setPages] = useState(0)
  const [done, setDone] = useState(0)
  const [error, setError] = useState('')

  useEffect(() => {
    let cancelled = false
    let destroy: (() => void) | undefined
    ;(async () => {
      try {
        const pdfjs = await import('pdfjs-dist')
        pdfjs.GlobalWorkerOptions.workerSrc = new URL('pdfjs-dist/build/pdf.worker.min.mjs', import.meta.url).toString()
        const data = new Uint8Array(await (await load()).arrayBuffer())
        const task = pdfjs.getDocument({ data })
        destroy = () => { void task.destroy() }
        const doc = await task.promise
        if (cancelled) return
        setPages(doc.numPages)
        const width = Math.min(host.current?.clientWidth ?? 800, 900)
        const ratio = Math.min(window.devicePixelRatio || 1, 2)
        for (let i = 1; i <= doc.numPages && !cancelled; i++) {
          const page = await doc.getPage(i)
          const base = page.getViewport({ scale: 1 })
          const viewport = page.getViewport({ scale: (width / base.width) * ratio })
          const canvas = document.createElement('canvas')
          canvas.width = Math.floor(viewport.width)
          canvas.height = Math.floor(viewport.height)
          canvas.style.width = '100%'
          canvas.style.display = 'block'
          canvas.setAttribute('aria-label', `Sayfa ${i}`)
          await page.render({ canvas, viewport }).promise
          if (cancelled) return
          const frame = document.createElement('div')
          frame.style.cssText = `background:#fff;border:1px solid ${colors.line};border-radius:4px;overflow:hidden;box-shadow:0 1px 2px rgba(0,0,0,.05)`
          frame.appendChild(canvas)
          host.current?.appendChild(frame)
          setDone(i)
        }
        if (!cancelled) onRendered?.(doc.numPages)
      } catch (e) {
        if (!cancelled) setError(e instanceof Error && e.message ? `Belge açılamadı: ${e.message}` : 'Belge açılamadı.')
      }
    })()
    return () => { cancelled = true; destroy?.(); if (host.current) host.current.innerHTML = '' }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  return (
    <Stack spacing={1}>
      {error && <Alert severity="error">{error}</Alert>}
      {!error && pages > 0 && done < pages && (
        <Box>
          <Typography variant="caption" color="text.secondary">Sayfalar yükleniyor… {done}/{pages}</Typography>
          <LinearProgress variant="determinate" value={(done / pages) * 100} color="secondary" />
        </Box>
      )}
      {!error && pages === 0 && <LinearProgress color="secondary" />}
      <Box ref={host} sx={{ display: 'grid', gap: 1.5 }} />
    </Stack>
  )
}
