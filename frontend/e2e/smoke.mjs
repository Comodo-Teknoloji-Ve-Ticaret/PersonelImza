// Uçtan uca tarayıcı testi: tanıtım sitesi, panel, personel ekranı (14 belge) ve işveren karşı imzası.
// Önkoşul: API boş bir geliştirme veritabanıyla çalışıyor (5080) ve "npm run build && npx vite preview --port 4173".
// Çalıştırma: npm run e2e   (CHROME_PATH ile Chrome yolu değiştirilebilir)
import puppeteer from 'puppeteer-core'
import fs from 'node:fs'

const BASE = process.env.BASE ?? 'http://localhost:4173'
const OUT = new URL('./ekran/', import.meta.url).pathname
fs.mkdirSync(OUT, { recursive: true })
const errors = []
const log = (...a) => console.log('•', ...a)

const browser = await puppeteer.launch({ executablePath: process.env.CHROME_PATH ?? '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', headless: true, args: ['--no-sandbox'] })
const watch = (page, tag) => {
  page.on('console', (m) => { if (m.type() === 'error') errors.push(`[${tag}] ${m.text()}`) })
  page.on('pageerror', (e) => errors.push(`[${tag}] pageerror ${e.message}`))
}
// Algoritmaya uygun, her çalıştırmada farklı T.C. kimlik no
const validTc = () => {
  const d = [1 + Math.floor(Math.random() * 9), ...Array.from({ length: 8 }, () => Math.floor(Math.random() * 10))]
  const d10 = (((d[0] + d[2] + d[4] + d[6] + d[8]) * 7 - (d[1] + d[3] + d[5] + d[7])) % 10 + 10) % 10
  const d11 = (d.reduce((a, b) => a + b, 0) + d10) % 10
  return d.join('') + d10 + d11
}
/** Kanvasa fare/parmakla imza çizer (iki kıvrımlı çizgi). */
const drawSignature = async (page) => {
  const box = await (await page.$('canvas[aria-label^="İmza alanı"]')).boundingBox()
  await page.mouse.move(box.x + 20, box.y + box.height * 0.6)
  await page.mouse.down()
  for (let i = 0; i <= 80; i++) {
    const t = i / 80
    await page.mouse.move(box.x + 20 + t * (box.width - 40), box.y + box.height * (0.55 + 0.25 * Math.sin(t * Math.PI * 4)))
  }
  await page.mouse.up()
}
const sleep = (ms) => new Promise((r) => setTimeout(r, ms))
const clickText = async (page, text, sel = 'button, a, [role=button], label') => {
  const ok = await page.evaluate((text, sel) => {
    const el = [...document.querySelectorAll(sel)].find((e) => e.textContent.trim().includes(text) && !e.disabled && e.offsetParent !== null)
    if (!el) return false
    el.click(); return true
  }, text, sel)
  if (!ok) throw new Error(`Bulunamadı: ${text}`)
}
const waitText = (page, text, timeout = 15000) => page.waitForFunction((t) => document.body.innerText.includes(t), { timeout }, text)
const shot = (page, name) => page.screenshot({ path: OUT + name + '.png', fullPage: false })

try {
  // ---------- Tanıtım sitesi ----------
  const site = await browser.newPage()
  watch(site, 'site')
  await site.setViewport({ width: 1366, height: 900 })
  await site.goto(BASE + '/', { waitUntil: 'networkidle2' })
  await shot(site, '01-home')
  await site.evaluate(() => document.getElementById('canli-demo').scrollIntoView())
  await clickText(site, 'Linke dokun')
  await site.type('#canli-demo input', '482913')
  await clickText(site, 'Doğrula')
  await waitText(site, 'KVKK Çalışan Aydınlatma Metni')
  await site.click('#canli-demo input[type=checkbox]')
  await clickText(site, 'Onayla ve devam et')
  await waitText(site, 'Belirsiz Süreli İş Sözleşmesi')
  await site.click('#canli-demo input[type=checkbox]')
  await clickText(site, 'Mobil imza ile imzala')
  await waitText(site, 'Demo tamamlandı', 6000)
  log('Canlı demo çalışıyor')
  for (const p of ['/ozellikler', '/e-imza', '/fiyatlar', '/sss', '/rehber/e-imza-ile-is-sozlesmesi']) {
    await site.goto(BASE + p, { waitUntil: 'networkidle2' })
  }
  await site.goto(BASE + '/demo', { waitUntil: 'networkidle2' })
  await site.type('#demo-name', 'Deneme Kişi')
  await site.type('#demo-company', 'Deneme Lojistik A.Ş.')
  await site.type('#demo-phone', '05321234567')
  await site.click('#demo-consent')
  await clickText(site, 'Deneme hesabı istiyorum')
  await waitText(site, 'Talebiniz alındı')
  log('Demo formu gönderildi')
  await site.setViewport({ width: 390, height: 844, isMobile: true })
  await site.goto(BASE + '/', { waitUntil: 'networkidle2' })
  await shot(site, '02-home-mobile')
  const overflow = await site.evaluate(() => document.documentElement.scrollWidth > window.innerWidth + 1)
  if (overflow) errors.push('Ana sayfa telefonda yatay taşıyor')

  // ---------- Panel: giriş ve gönderim ----------
  const panel = await browser.newPage()
  watch(panel, 'panel')
  await panel.setViewport({ width: 1366, height: 900 })
  await panel.goto(BASE + '/panel', { waitUntil: 'networkidle2' })
  await panel.waitForSelector('#email')
  await panel.type('#email', 'ik@ornek.test')
  await panel.type('#password', 'Demo2026!guvenli')
  await clickText(panel, 'Giriş yap')
  await waitText(panel, 'Personelde bekleyen')
  await shot(panel, '03-dashboard')
  log('Panele giriş yapıldı')
  await panel.goto(BASE + '/panel/personel', { waitUntil: 'networkidle2' })
  await waitText(panel, 'Ayşe Demir')
  const tag = Date.now().toString().slice(-6)
  await clickText(panel, 'Personel ekle')
  await panel.waitForSelector('#e-first')
  await panel.type('#e-first', 'Deniz')
  await panel.type('#e-last', 'Test' + tag)
  await panel.type('#e-phone', '0532' + tag + '9')
  await panel.type('#e-tc', validTc())
  await panel.type('#e-pos', 'Satış Uzmanı')
  await clickText(panel, 'Kaydet ve evrak gönder', '.MuiDialogActions-root button')
  await waitText(panel, 'için evrak gönder')
  await panel.waitForFunction(() => document.body.innerText.includes('14 belge, 30 sayfa'))
  await sleep(300)
  await shot(panel, '04-send-dialog')
  await clickText(panel, 'Gönder', '.MuiDialogActions-root button')
  await waitText(panel, 'Evraklar gönderildi')
  const link = await panel.evaluate(() => [...document.querySelectorAll('.MuiDialog-root p')].map((p) => p.textContent).find((t) => t.includes('/imza/')))
  log('Link:', link)
  const signUrl = BASE + new URL(link).pathname

  // ---------- Personel ekranı (telefon) ----------
  const phone = await browser.newPage()
  await phone.bringToFront()
  watch(phone, 'personel')
  await phone.setViewport({ width: 390, height: 844, isMobile: true, hasTouch: true })
  await phone.goto(signUrl, { waitUntil: 'networkidle2' })
  await waitText(phone, 'Merhaba Deniz')
  await shot(phone, '05-sign-intro')
  await clickText(phone, 'Kod gönder')
  await waitText(phone, 'Demo ortamı')
  const code = await phone.evaluate(() => document.querySelector('.MuiAlert-message b').textContent)
  await phone.type('#otp', code)
  await clickText(phone, 'Doğrula')
  await waitText(phone, 'Evraklarınız')
  await shot(phone, '06-sign-list')
  await clickText(phone, 'Başla')
  for (let i = 0; i < 14; i++) {
    await phone.waitForFunction(() => document.body.innerText.includes('Belge ') && document.body.innerText.includes('belge sonu'))
    const title = await phone.$eval('h1', (h) => h.textContent)
    await phone.evaluate(() => window.scrollTo(0, document.body.scrollHeight))
    await sleep(300)
    await phone.waitForFunction(() => { const c = document.querySelector('input[type=checkbox]'); return c && !c.disabled })
    await phone.click('input[type=checkbox]')
    const body = await phone.evaluate(() => document.body.innerText)
    if (i === 0) await shot(phone, '07-sign-doc')
    if (body.includes('Mobil imza ile imzala')) {
      await clickText(phone, 'Mobil imza ile imzala')
      await waitText(phone, 'onay mesajı')
      await phone.waitForFunction((t) => document.querySelector('h1')?.textContent !== t || document.body.innerText.includes('Son adım'), { timeout: 20000 }, title)
    } else if (body.includes('Bu belge için kod gönder')) {
      await clickText(phone, 'Bu belge için kod gönder')
      await waitText(phone, 'Demo kodu')
      const c2 = await phone.evaluate(() => [...document.querySelectorAll('.MuiAlert-message b')].pop().textContent)
      await phone.type('#doc-code', c2)
      await clickText(phone, 'Onayla ve devam et')
      await phone.waitForFunction((t) => document.querySelector('h1')?.textContent !== t, { timeout: 10000 }, title)
    } else {
      await clickText(phone, 'Onayla ve devam et')
      await phone.waitForFunction((t) => document.querySelector('h1')?.textContent !== t, { timeout: 10000 }, title)
    }
    log(`Belge ${i + 1}: ${title}`)
  }
  await waitText(phone, 'Son adım')
  await phone.click('input[type=checkbox]')
  await drawSignature(phone)
  await waitText(phone, 'İmza alındı')
  await phone.screenshot({ path: OUT + '08a-signature.png' })
  await clickText(phone, 'Son onay kodunu gönder')
  await waitText(phone, 'Demo ortamı: kod')
  const c3 = await phone.evaluate(() => document.querySelector('.MuiAlert-message b').textContent)
  await phone.type('#otp', c3)
  await clickText(phone, 'Doğrula')
  await waitText(phone, 'Evraklarınız tamamlandı')
  await shot(phone, '08-sign-done')
  log('Personel tarafı tamamlandı')

  // ---------- İşveren karşı imzası ----------
  await panel.bringToFront() // arka plandaki sekmede tarayıcı zamanlayıcıları durdurur
  await panel.goto(BASE + '/panel/surecler?durum=AwaitingEmployer', { waitUntil: 'networkidle2' })
  log('Süreç listesi açıldı')
  await panel.waitForFunction(() => document.querySelector('tbody tr'), { timeout: 15000 })
  await panel.evaluate(() => document.querySelector('tbody tr').click())
  await waitText(panel, 'Belgeler ve delil kaydı')
  log('Süreç ayrıntısı açıldı')
  for (let k = 0; k < 2; k++) {
    await panel.evaluate(() => {
      const row = [...document.querySelectorAll('.MuiAccordion-root')].find((a) => a.innerText.includes('İşveren imzası bekliyor'))
      row.querySelector('.MuiAccordionSummary-root').click()
    })
    await sleep(600)
    await panel.evaluate(() => [...document.querySelectorAll('button')].find((b) => b.textContent.includes('İşveren adına imzala') && !b.disabled).click())
    await panel.waitForSelector('.MuiDialog-root')
    await clickText(panel, 'Mobil imza ile imzala', '.MuiDialogActions-root button')
    await panel.waitForFunction(() => !document.querySelector('.MuiDialog-root'), { timeout: 30000 })
    await sleep(800)
  }
  await waitText(panel, 'Onaylı PDF')
  await panel.evaluate(() => window.scrollTo(0, 0))
  await shot(panel, '09-process-completed')
  log('Süreç tamamlandı, PDF hazır')
} catch (e) {
  errors.push('TEST HATASI: ' + e.message)
  for (const p of await browser.pages()) await p.screenshot({ path: OUT + `hata-${Date.now()}.png` }).catch(() => {})
} finally {
  await browser.close()
}
const relevant = errors.filter((e) => !e.includes('401') && !e.includes('Failed to load resource'))
console.log(relevant.length ? `\nHATALAR (${relevant.length}):\n` + relevant.join('\n') : '\nHata yok.')
console.log(`(yok sayılan 401/yükleme kaydı: ${errors.length - relevant.length})`)
process.exitCode = relevant.length ? 1 : 0
