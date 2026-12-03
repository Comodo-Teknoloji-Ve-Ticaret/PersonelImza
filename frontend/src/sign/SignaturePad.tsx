import { Box, Button, Stack, Typography } from '@mui/material'
import { useEffect, useRef, useState } from 'react'
import { colors } from '../theme'

/**
 * Parmakla / fareyle imza çizme alanı. Çizim yumuşak çizgilerle kaydedilir; sonuç saydam zeminli PNG (data URL).
 * Çok kısa bir karalama imza sayılmaz (en az ~60 nokta).
 */
export function SignaturePad({ onChange }: { onChange: (dataUrl: string | null) => void }) {
  const canvas = useRef<HTMLCanvasElement>(null)
  const drawing = useRef(false)
  const last = useRef<{ x: number; y: number } | null>(null)
  const points = useRef(0)
  const [empty, setEmpty] = useState(true)

  // Ekran yoğunluğuna göre net çizim; boyut değişince (telefon döndürülürse) temizlenir.
  useEffect(() => {
    const c = canvas.current!
    const fit = () => {
      const ratio = Math.min(window.devicePixelRatio || 1, 3)
      const rect = c.getBoundingClientRect()
      c.width = Math.round(rect.width * ratio)
      c.height = Math.round(rect.height * ratio)
      const ctx = c.getContext('2d')!
      ctx.scale(ratio, ratio)
      ctx.lineCap = 'round'
      ctx.lineJoin = 'round'
      ctx.strokeStyle = '#0B1F3A'
      ctx.lineWidth = 2.4
      points.current = 0
      setEmpty(true)
      onChange(null)
    }
    fit()
    window.addEventListener('resize', fit)
    return () => window.removeEventListener('resize', fit)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  const pos = (e: React.PointerEvent) => {
    const r = canvas.current!.getBoundingClientRect()
    return { x: e.clientX - r.left, y: e.clientY - r.top }
  }
  const down = (e: React.PointerEvent) => {
    e.preventDefault()
    canvas.current!.setPointerCapture(e.pointerId)
    drawing.current = true
    last.current = pos(e)
  }
  const move = (e: React.PointerEvent) => {
    if (!drawing.current || !last.current) return
    e.preventDefault()
    const p = pos(e)
    const ctx = canvas.current!.getContext('2d')!
    const mid = { x: (last.current.x + p.x) / 2, y: (last.current.y + p.y) / 2 }
    ctx.beginPath()
    ctx.moveTo(last.current.x, last.current.y)
    ctx.quadraticCurveTo(last.current.x, last.current.y, mid.x, mid.y)
    ctx.lineTo(p.x, p.y)
    ctx.stroke()
    last.current = p
    points.current++
  }
  const up = () => {
    if (!drawing.current) return
    drawing.current = false
    last.current = null
    const ok = points.current >= 60
    setEmpty(!ok)
    onChange(ok ? canvas.current!.toDataURL('image/png') : null)
  }
  const clear = () => {
    const c = canvas.current!
    c.getContext('2d')!.clearRect(0, 0, c.width, c.height)
    points.current = 0
    setEmpty(true)
    onChange(null)
  }

  return (
    <Stack spacing={1}>
      <Box sx={{ position: 'relative', border: `1.5px dashed ${colors.line}`, borderRadius: 2, bgcolor: '#fff', overflow: 'hidden' }}>
        <Box component="canvas" ref={canvas} aria-label="İmza alanı: parmağınızla imzanızı çizin"
          onPointerDown={down} onPointerMove={move} onPointerUp={up} onPointerLeave={up} onPointerCancel={up}
          sx={{ display: 'block', width: '100%', height: 180, touchAction: 'none', cursor: 'crosshair' }} />
        <Box sx={{ position: 'absolute', left: 16, right: 16, bottom: 36, borderTop: `1px solid ${colors.line}`, pointerEvents: 'none' }} />
        {empty && (
          <Typography variant="body2" color="text.secondary" sx={{ position: 'absolute', inset: 0, display: 'grid', placeItems: 'center', pointerEvents: 'none' }}>
            İmzanızı buraya parmağınızla çizin
          </Typography>
        )}
      </Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center">
        <Typography variant="caption" color={empty ? 'text.secondary' : 'success.main'}>{empty ? 'İmza bekleniyor' : 'İmza alındı'}</Typography>
        <Button size="small" onClick={clear}>Temizle</Button>
      </Stack>
    </Stack>
  )
}
