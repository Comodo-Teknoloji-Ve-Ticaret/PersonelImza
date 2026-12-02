// Tanıtım sayfalarını HTML'e çevirir; sitemap.xml, robots.txt ve llms.txt üretir.
// Panel ve imza ekranı için arama motorlarına kapalı "app.html" kabuğu bırakır.
import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
const dist = path.join(root, 'dist')
const mod = await import(pathToFileURL(path.join(root, 'dist-ssr', 'entry-server.js')).href)
const { render, headFor, seoPages, SITE_URL, brand, faqs, guides, plans } = mod

const template = fs.readFileSync(path.join(dist, 'index.html'), 'utf8')
const base = (process.env.BASE_PATH ?? (template.includes('/PersonelImza/assets/') ? '/PersonelImza' : '')).replace(/\/$/, '')

// SPA kabuğu (panel, imza ekranı): indekslenmez.
fs.writeFileSync(path.join(dist, 'app.html'),
  template.replace('<!--app-head-->', '<title>Personel İmza</title>\n    <meta name="robots" content="noindex,nofollow" />').replace('<!--app-html-->', ''))

for (const page of seoPages) {
  const { html, css } = render(page.path, base)
  const out = template
    .replace('<!--app-head-->', `${headFor(page.path)}\n    ${css}`)
    .replace('<div id="root"><!--app-html--></div>', `<div id="root" data-ssr="1" data-path="${page.path}">${html}</div>`)
  const dir = path.join(dist, page.path)
  fs.mkdirSync(dir, { recursive: true })
  fs.writeFileSync(path.join(dir, 'index.html'), out)
}

// 404 sayfası: GitHub Pages bilinmeyen yollar için 404.html'i verir; SPA yolları (panel, imza) da buradan açılır.
fs.copyFileSync(path.join(dist, 'app.html'), path.join(dist, '404.html'))

const today = new Date().toISOString().slice(0, 10)
fs.writeFileSync(path.join(dist, 'sitemap.xml'),
  `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n` +
  seoPages.map((p) => `  <url><loc>${SITE_URL}${p.path === '/' ? '/' : p.path}</loc><lastmod>${today}</lastmod><changefreq>${p.changefreq ?? 'monthly'}</changefreq><priority>${p.priority ?? 0.5}</priority></url>`).join('\n') +
  `\n</urlset>\n`)

fs.writeFileSync(path.join(dist, 'robots.txt'),
  `User-agent: *\nAllow: /\nDisallow: /panel\nDisallow: /imza/\nDisallow: /api/\n\nSitemap: ${SITE_URL}/sitemap.xml\n`)

// Üretken yapay zekâ arama motorları için özet (llms.txt).
const money = (n) => n === null ? 'teklif usulü' : `${n.toLocaleString('tr-TR')} TL + KDV / ay`
fs.writeFileSync(path.join(dist, 'llms.txt'), [
  `# ${brand.name}`,
  '',
  `> ${brand.description}`,
  '',
  '## Ne işe yarar',
  '- İşveren yeni personeli panele ekler ve evrak setini seçer; personele SMS ile kişiye özel link gider.',
  '- Personel telefonuna gelen tek kullanımlık kodla kimliğini doğrular, belgeleri sırayla okuyup onaylar.',
  '- Yazılı şekil gereken belgeler (iş sözleşmesi, rekabet yasağı, fazla çalışma onayı) mobil imza veya e-imzayla (5070 sayılı Kanun, güvenli elektronik imza) ya da ıslak imzayla alınır.',
  '- İşveren adına yetkili kişi karşı imzayı panelden atar. Süreç sonunda onay tutanağı PDF üretilir.',
  '- Delil kaydı: belge metni ve SHA-256 özeti, onay zamanı, IP, cihaz, doğrulanan telefon, okuma süresi, imza ve sertifika bilgisi.',
  '',
  '## Fiyatlar',
  ...plans.map((p) => `- ${p.name}: ${money(p.price)} — ${p.features.join(', ')}`),
  `- ${brand.trialDays} gün ücretsiz deneme, kredi kartı gerekmez.`,
  '',
  '## Sayfalar',
  ...seoPages.map((p) => `- [${p.title}](${SITE_URL}${p.path === '/' ? '/' : p.path}): ${p.description}`),
  '',
  '## Sık sorulan sorular',
  ...faqs.flatMap((f) => [`### ${f.q}`, f.a, '']),
  '## Rehberler',
  ...guides.flatMap((g) => [`### ${g.title}`, ...g.sections.flatMap((s) => [`**${s.h}.** ${s.p.join(' ')}`]), '']),
  `İletişim: ${brand.email}`,
  '',
].join('\n'))

fs.rmSync(path.join(root, 'dist-ssr'), { recursive: true, force: true })
console.log(`Önceden üretildi: ${seoPages.length} sayfa, sitemap.xml, robots.txt, llms.txt, app.html`)
