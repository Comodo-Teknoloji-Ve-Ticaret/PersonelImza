import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// "pages" modu: GitHub Pages tanıtım yayını (https://<org>.github.io/PersonelImza/).
export default defineConfig(({ mode }) => ({
  base: mode === 'pages' ? '/PersonelImza/' : '/',
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { '/api': { target: 'http://localhost:5080', changeOrigin: false } },
  },
  ssr: { noExternal: ['@mui/material', '@mui/icons-material', '@mui/system', '@mui/utils', '@mui/styled-engine', '@mui/x-charts'] },
  build: {
    chunkSizeWarningLimit: 1200,
  },
}))
