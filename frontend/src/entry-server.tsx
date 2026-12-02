import { CacheProvider } from '@emotion/react'
import createEmotionServer from '@emotion/server/create-instance'
import { renderToString } from 'react-dom/server'
import { StaticRouter } from 'react-router'
import { Root } from './App'
import { createEmotionCache } from './theme'
export { headFor } from './site/head'
export { seoPages, SITE_URL, brand, faqs, guides, plans } from './site/config'

/** Önceden üretim (prerender): bir tanıtım sayfasını HTML'e ve kritik CSS'e çevirir. */
export function render(url: string, basename: string) {
  const cache = createEmotionCache()
  const { extractCriticalToChunks, constructStyleTagsFromChunks } = createEmotionServer(cache)
  const html = renderToString(
    <CacheProvider value={cache}>
      <StaticRouter location={basename + url} basename={basename || undefined}>
        <Root />
      </StaticRouter>
    </CacheProvider>,
  )
  const css = constructStyleTagsFromChunks(extractCriticalToChunks(html))
  return { html, css }
}
