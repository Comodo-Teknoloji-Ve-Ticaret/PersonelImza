// Personelin dolduracağı alanlar: kurye franchise setiyle telefon ekranında form → belge → tablo kontrolü.
import puppeteer from 'puppeteer-core'
const API = 'http://localhost:5080/api', BASE = process.env.BASE ?? 'http://localhost:5173', OUT = process.argv[2]
const j = async (r) => { const t = await r.text(); if (!r.ok) throw new Error(r.status + ' ' + t); return t ? JSON.parse(t) : {} }
const login = await j(await fetch(API + '/auth/login', { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Requested-With': 'personelimza' }, body: JSON.stringify({ userName: 'ik@ornek.test', password: 'Demo2026!guvenli' }) }))
const H = { 'Content-Type': 'application/json', Authorization: 'Bearer ' + login.auth.accessToken, 'X-Requested-With': 'personelimza' }
const pkg = (await j(await fetch(API + '/packages', { headers: H }))).find((p) => p.name === 'Kurye franchise sözleşme seti')
const emp = await j(await fetch(API + '/employees', { method: 'POST', headers: H, body: JSON.stringify({ firstName: 'Mehmet', lastName: 'Kurye', phone: '0532' + Math.floor(1000000 + Math.random() * 8999999), email: 'mehmet.kurye@ornek.com' }) }))
const proc = await j(await fetch(API + '/processes', { method: 'POST', headers: H, body: JSON.stringify({ employeeId: emp.id, packageId: pkg.id, sendSms: true, sendEmail: false }) }))
const token = proc.link.split('/').pop()
const browser = await puppeteer.launch({ executablePath: '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', headless: true, args: ['--no-sandbox'] })
const errors = []
const page = await browser.newPage()
page.on('pageerror', (e) => errors.push(e.message)); page.on('console', (m) => m.type() === 'error' && errors.push(m.text()))
await page.setViewport({ width: 390, height: 844, deviceScaleFactor: 2, isMobile: true, hasTouch: true })
const text = (t) => page.waitForFunction((t) => document.body.innerText.includes(t), { timeout: 15000 }, t)
const click = (t) => page.evaluate((t) => { const b = [...document.querySelectorAll('button')].find((e) => e.textContent.includes(t) && !e.disabled); if (!b) throw new Error('yok ' + t); b.click() }, t)
await page.goto(`${BASE}/imza/${token}`, { waitUntil: 'networkidle2' })
await text('Kod gönder'); await page.screenshot({ path: OUT + '/0-giris.png' }); await click('Kod gönder')
await text('Kod:'); const code = await page.evaluate(() => document.body.innerText.match(/Kod: (\d{6})/)[1])
await page.type('input', code); await click('Doğrula').catch(() => page.keyboard.press('Enter'))
await text('Önce bilgilerinizi doldurun')
await page.screenshot({ path: OUT + '/1-form.png' })
await click('Kaydet ve belgelere geç'); await text('Lütfen tüm alanları doldurun')
const fill = { 'Vergi dairesi': 'Düden', 'Vergi kimlik no (VKN)': '1234567890', 'Adres': 'Kepez Mah. 2540 Sk. No:5\nKepez / Antalya', 'E-posta': 'mehmet@ornek.com', 'Plaka': '07 ABC 123', 'Marka / model': 'Honda PCX', 'Model yılı': '2024', 'Şasi no': 'JH2KF1234', 'Motor no': 'KF12E-998', 'Sürücünün T.C. kimlik no': '10000000146', 'Sürücünün adresi': 'Kepez / Antalya', 'Sürücü belgesi veriliş tarihi': '01.03.2019', 'Sürücü sicil numarası': '123456' }
const labels = await page.evaluate(() => [...document.querySelectorAll('input[id^="f-"], textarea[id^="f-"]')].map((e) => e.id.slice(2)))
for (const l of labels) {
  const el = await page.$(`[id="f-${l}"]`)
  const cur = await page.evaluate((e) => e.value, el)
  if (!cur) await el.type(fill[l] ?? '1')
}
await click('Kaydet ve belgelere geç'); await text('istenen belgelerin hepsini yükleyin')
await page.screenshot({ path: OUT + '/2a-belge-eksik.png', fullPage: true })
// Zorunlu belgeler: her satırdaki gizli dosya girişine resim verilir.
const sample = new URL('./ornek-belge.png', import.meta.url).pathname
const n = (await page.$$('input[type=file]')).length
for (let i = 0; i < n; i++) {
  const inputs = await page.$$('input[type=file]')
  await inputs[i].uploadFile(sample)
  await page.waitForFunction((k) => document.body.innerText.split('Yüklendi ·').length - 1 >= k, { timeout: 15000 }, i + 1)
}
await page.screenshot({ path: OUT + '/2-form-dolu.png', fullPage: true })
await click('Kaydet ve belgelere geç'); await text('Bilgileriniz')
await page.screenshot({ path: OUT + '/3-liste.png' })
await click('Başla'); await text('Vergi dairesi: Düden')
await page.screenshot({ path: OUT + '/4-belge.png', fullPage: false })
const ov = await page.evaluate(async (t) => (await fetch(`/api/sign/${t}/documents`, { headers: { 'X-Sign-Session': sessionStorage.getItem('pi-sign:' + t), 'X-Requested-With': 'personelimza' } })).json(), token)
console.log('form', ov.form.length, 'done', ov.formDone, 'docs', ov.documents.length)
// Tablo içeren belge
await page.goto(`${BASE}/imza/${token}`, { waitUntil: 'networkidle2' }); await text('Bilgileriniz')
await page.evaluate(() => [...document.querySelectorAll('p')].find((p) => p.textContent.includes('Kalite Standartları')).click())
await text('Kalite standardı'); await page.evaluate(() => document.querySelector('table').scrollIntoView())
await page.screenshot({ path: OUT + '/5-tablo.png' })
console.log('token', token, 'process', proc.id)
console.log('errors', errors)
await browser.close()
