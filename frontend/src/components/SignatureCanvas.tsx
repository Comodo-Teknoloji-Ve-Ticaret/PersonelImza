import { Eraser, PenTool, Sparkles } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'

interface Props {
  employeeName: string
  value: string | null
  onChange: (dataUrl: string | null) => void
}

export default function SignatureCanvas({ employeeName, value, onChange }: Props) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null)
  const [isDrawing, setIsDrawing] = useState(false)
  const [hasStroke, setHasStroke] = useState(Boolean(value))

  useEffect(() => {
    const canvas = canvasRef.current
    if (!canvas) return
    const ctx = canvas.getContext('2d')
    if (!ctx) return
    ctx.lineCap = 'round'
    ctx.lineJoin = 'round'
    ctx.lineWidth = 2.8
    ctx.strokeStyle = '#1e3a8a'
  }, [])

  const getCoords = (e: React.PointerEvent<HTMLCanvasElement>) => {
    const canvas = canvasRef.current!
    const rect = canvas.getBoundingClientRect()
    const scaleX = canvas.width / rect.width
    const scaleY = canvas.height / rect.height
    return {
      x: (e.clientX - rect.left) * scaleX,
      y: (e.clientY - rect.top) * scaleY,
    }
  }

  const startDrawing = (e: React.PointerEvent<HTMLCanvasElement>) => {
    const canvas = canvasRef.current
    if (!canvas) return
    const ctx = canvas.getContext('2d')
    if (!ctx) return
    canvas.setPointerCapture(e.pointerId)
    const { x, y } = getCoords(e)
    ctx.beginPath()
    ctx.moveTo(x, y)
    setIsDrawing(true)
  }

  const draw = (e: React.PointerEvent<HTMLCanvasElement>) => {
    if (!isDrawing) return
    const canvas = canvasRef.current
    if (!canvas) return
    const ctx = canvas.getContext('2d')
    if (!ctx) return
    const { x, y } = getCoords(e)
    ctx.lineTo(x, y)
    ctx.stroke()
    setHasStroke(true)
  }

  const stopDrawing = () => {
    if (!isDrawing) return
    setIsDrawing(false)
    const canvas = canvasRef.current
    if (canvas && hasStroke) {
      onChange(canvas.toDataURL('image/png'))
    }
  }

  const clearCanvas = () => {
    const canvas = canvasRef.current
    if (!canvas) return
    const ctx = canvas.getContext('2d')
    if (!ctx) return
    ctx.clearRect(0, 0, canvas.width, canvas.height)
    setHasStroke(false)
    onChange(null)
  }

  const generateAutoSignature = () => {
    const canvas = canvasRef.current
    if (!canvas) return
    const ctx = canvas.getContext('2d')
    if (!ctx) return
    ctx.clearRect(0, 0, canvas.width, canvas.height)
    ctx.save()
    ctx.font = 'italic 700 44px "Caveat", cursive, serif'
    ctx.fillStyle = '#1e3a8a'
    ctx.translate(45, 95)
    ctx.rotate(-0.06)
    ctx.fillText(employeeName, 0, 0)

    // Flourish underline stroke
    ctx.beginPath()
    ctx.strokeStyle = '#1e3a8a'
    ctx.lineWidth = 2.4
    ctx.moveTo(0, 12)
    ctx.quadraticCurveTo(130, -6, 280, 8)
    ctx.stroke()
    ctx.restore()

    setHasStroke(true)
    onChange(canvas.toDataURL('image/png'))
  }

  return (
    <div className="sig-box">
      <div className="sig-toolbar">
        <span className="sig-hint">
          <PenTool size={15} /> Parmağınızla veya fare ile kutunun içine ıslak imzanızı çizin
        </span>
        <div className="sig-actions">
          <button type="button" className="btn btn-sm btn-outline" onClick={generateAutoSignature}>
            <Sparkles size={14} /> Otomatik Kaligrafik İmza
          </button>
          <button type="button" className="btn btn-sm btn-ghost" onClick={clearCanvas}>
            <Eraser size={14} /> Temizle
          </button>
        </div>
      </div>

      <div className="sig-canvas-wrap">
        <canvas
          ref={canvasRef}
          width={560}
          height={170}
          className="sig-canvas"
          onPointerDown={startDrawing}
          onPointerMove={draw}
          onPointerUp={stopDrawing}
          onPointerLeave={stopDrawing}
        />
        <div className="sig-baseline">
          <span>İmza Çizgisi · {employeeName}</span>
        </div>
      </div>
    </div>
  )
}
