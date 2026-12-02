import { brand, faqs, guides, plans, seoFor, SITE_URL } from './config'

/** Bir sayfanın <head> etiketleri: başlık, açıklama, kanonik adres, Open Graph ve yapısal veri (JSON-LD). Önceden üretilen HTML'e eklenir. */
export function headFor(path: string): string {
  const seo = seoFor(path)
  if (!seo) return ''
  const url = SITE_URL + (seo.path === '/' ? '/' : seo.path)
  const tags = [
    `<title>${esc(seo.title)}</title>`,
    `<meta name="description" content="${esc(seo.description)}" />`,
    `<link rel="canonical" href="${url}" />`,
    `<meta name="robots" content="index,follow,max-image-preview:large" />`,
    `<meta property="og:type" content="${seo.path.startsWith('/rehber/') ? 'article' : 'website'}" />`,
    `<meta property="og:locale" content="tr_TR" />`,
    `<meta property="og:site_name" content="${esc(brand.name)}" />`,
    `<meta property="og:title" content="${esc(seo.title)}" />`,
    `<meta property="og:description" content="${esc(seo.description)}" />`,
    `<meta property="og:url" content="${url}" />`,
    `<meta property="og:image" content="${SITE_URL}/og.png" />`,
    `<meta name="twitter:card" content="summary_large_image" />`,
    ...structuredData(seo.path, url).map((d) => `<script type="application/ld+json">${JSON.stringify(d).replace(/</g, '\\u003c')}</script>`),
  ]
  return tags.join('\n    ')
}

function structuredData(path: string, url: string): object[] {
  const org = {
    '@context': 'https://schema.org',
    '@type': 'Organization',
    '@id': `${SITE_URL}/#org`,
    name: brand.name,
    legalName: brand.legalName,
    url: SITE_URL,
    logo: `${SITE_URL}/favicon.svg`,
    email: brand.email,
    telephone: brand.phone,
    address: { '@type': 'PostalAddress', addressLocality: brand.city, addressCountry: 'TR' },
  }
  const software = {
    '@context': 'https://schema.org',
    '@type': 'SoftwareApplication',
    name: brand.name,
    applicationCategory: 'BusinessApplication',
    applicationSubCategory: 'İK / elektronik imza',
    operatingSystem: 'Web',
    inLanguage: 'tr',
    description: brand.description,
    url: SITE_URL,
    publisher: { '@id': `${SITE_URL}/#org` },
    offers: plans.filter((p) => p.price !== null).map((p) => ({
      '@type': 'Offer',
      name: p.name,
      price: p.price,
      priceCurrency: 'TRY',
      priceSpecification: { '@type': 'UnitPriceSpecification', price: p.price, priceCurrency: 'TRY', unitText: 'MONTH', valueAddedTaxIncluded: false },
    })),
    featureList: [
      'SMS ile kişiye özel imza linki',
      'Tek kullanımlık kodla kimlik doğrulama',
      'Mobil imza ve e-imza (5070 sayılı Kanun)',
      'İşveren karşı imzası',
      'Sürümlü belge şablonları',
      'Onay tutanağı PDF ve denetim kaydı',
    ],
  }
  const faqPage = {
    '@context': 'https://schema.org',
    '@type': 'FAQPage',
    mainEntity: faqs.map((f) => ({ '@type': 'Question', name: f.q, acceptedAnswer: { '@type': 'Answer', text: f.a } })),
  }
  const crumbs = (items: [string, string][]) => ({
    '@context': 'https://schema.org',
    '@type': 'BreadcrumbList',
    itemListElement: items.map(([name, href], i) => ({ '@type': 'ListItem', position: i + 1, name, item: SITE_URL + href })),
  })

  const out: object[] = [org]
  if (path === '/') {
    out.push({ '@context': 'https://schema.org', '@type': 'WebSite', name: brand.name, url: SITE_URL, inLanguage: 'tr' }, software, faqPage)
  } else if (path === '/fiyatlar') out.push(software, crumbs([['Ana sayfa', '/'], ['Fiyatlar', '/fiyatlar']]))
  else if (path === '/sss') out.push(faqPage, crumbs([['Ana sayfa', '/'], ['SSS', '/sss']]))
  else if (path === '/e-imza') {
    out.push({
      '@context': 'https://schema.org',
      '@type': 'HowTo',
      name: 'İşe giriş evrakları online nasıl imzalatılır?',
      inLanguage: 'tr',
      step: [
        'Personeli panele ekleyin ve evrak setini seçin.',
        'Sistem personele SMS ile kişiye özel link gönderir.',
        'Personel telefonuna gelen kodla kimliğini doğrular.',
        'Personel her belgeyi okuyup belgenin yöntemine göre onaylar veya mobil imza / e-imza ile imzalar.',
        'Gerekli belgelerde işveren adına yetkili kişi karşı imzayı atar.',
        'Sistem onay tutanağı PDF\'ini üretir ve personele kopyasını gönderir.',
      ].map((text, i) => ({ '@type': 'HowToStep', position: i + 1, text })),
    }, crumbs([['Ana sayfa', '/'], ['E-imza süreci', '/e-imza']]))
  } else if (path.startsWith('/rehber/')) {
    const g = guides.find((x) => `/rehber/${x.slug}` === path)
    if (g) {
      out.push({
        '@context': 'https://schema.org',
        '@type': 'Article',
        headline: g.title,
        description: g.description,
        inLanguage: 'tr',
        dateModified: g.updated,
        datePublished: g.updated,
        mainEntityOfPage: url,
        author: { '@id': `${SITE_URL}/#org` },
        publisher: { '@id': `${SITE_URL}/#org` },
      }, crumbs([['Ana sayfa', '/'], ['Rehber', '/rehber'], [g.title, path]]))
    }
  }
  return out
}

function esc(s: string) {
  return s.replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
}
