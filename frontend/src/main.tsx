import '@fontsource/manrope/700.css'
import '@fontsource/manrope/800.css'
import '@fontsource/ibm-plex-sans/400.css'
import '@fontsource/ibm-plex-sans/500.css'
import '@fontsource/ibm-plex-sans/600.css'
import { CacheProvider } from '@emotion/react'
import { StrictMode } from 'react'
import { createRoot, hydrateRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { Root } from './App'
import { createEmotionCache } from './theme'

const el = document.getElementById('root')!
const app = (
  <StrictMode>
    <CacheProvider value={createEmotionCache()}>
      <BrowserRouter basename={import.meta.env.BASE_URL.replace(/\/$/, '')}>
        <Root />
      </BrowserRouter>
    </CacheProvider>
  </StrictMode>
)

// Tanıtım sayfaları önceden HTML olarak üretilir (arama motorları ve hız için); tarayıcıda canlandırılır.
// Yalnız önceden üretildiği adreste canlandırılır; başka bir adrese düşen kabukta sayfa sıfırdan çizilir.
const base = import.meta.env.BASE_URL.replace(/\/$/, '')
const here = (location.pathname.slice(base.length).replace(/\/+$/, '') || '/')
if (el.dataset.ssr === '1' && el.dataset.path === here) hydrateRoot(el, app)
else {
  el.innerHTML = ''
  createRoot(el).render(app)
}
