import { CssBaseline, ThemeProvider } from '@mui/material'
import { lazy, Suspense } from 'react'
import { Route, Routes } from 'react-router-dom'
import { MarketingLayout } from './marketing/MarketingLayout'
import { HomePage } from './marketing/pages/HomePage'
import { FeaturesPage } from './marketing/pages/FeaturesPage'
import { ESignPage } from './marketing/pages/ESignPage'
import { PricingPage } from './marketing/pages/PricingPage'
import { FaqPage } from './marketing/pages/FaqPage'
import { GuidesPage, GuidePage } from './marketing/pages/GuidesPage'
import { DemoPage } from './marketing/pages/DemoPage'
import { KvkkPage } from './marketing/pages/KvkkPage'
import { NotFoundPage } from './marketing/pages/NotFoundPage'
import { Loading } from './app/components/Loading'
import { theme } from './theme'

// Panel ve imza ekranı ayrı paketlerde: tanıtım sayfaları hafif kalır.
const PanelApp = lazy(() => import('./app/PanelApp'))
const SignPage = lazy(() => import('./sign/SignPage'))

export function Root() {
  return (
    <ThemeProvider theme={theme}>
      <CssBaseline />
      <Routes>
        <Route element={<MarketingLayout />}>
          <Route index element={<HomePage />} />
          <Route path="ozellikler" element={<FeaturesPage />} />
          <Route path="e-imza" element={<ESignPage />} />
          <Route path="fiyatlar" element={<PricingPage />} />
          <Route path="sss" element={<FaqPage />} />
          <Route path="rehber" element={<GuidesPage />} />
          <Route path="rehber/:slug" element={<GuidePage />} />
          <Route path="demo" element={<DemoPage />} />
          <Route path="kvkk" element={<KvkkPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
        <Route path="panel/*" element={<Suspense fallback={<Loading full />}><PanelApp /></Suspense>} />
        <Route path="imza/:token" element={<Suspense fallback={<Loading full />}><SignPage /></Suspense>} />
      </Routes>
    </ThemeProvider>
  )
}
