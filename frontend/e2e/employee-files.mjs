// Personel listesinde "Evrakları göster": personelin yüklediği belgeler görünür mü? (Önce form-check.mjs çalıştırılmalı.)
import puppeteer from 'puppeteer-core'
const BASE = process.env.BASE ?? 'http://localhost:5173', OUT = process.argv[2]
const browser = await puppeteer.launch({ executablePath: '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', headless: true, args: ['--no-sandbox'] })
const page = await browser.newPage(); const errors = []
page.on('pageerror', (e) => errors.push(e.message))
await page.setViewport({ width: 1280, height: 900 })
const text = (t) => page.waitForFunction((t) => document.body.innerText.includes(t), { timeout: 15000 }, t)
await page.goto(`${BASE}/panel/giris`, { waitUntil: 'networkidle2' })
await page.type('#email', 'ik@ornek.test'); await page.type('#password', 'Demo2026!guvenli'); await page.keyboard.press('Enter')
await page.waitForFunction(() => !location.pathname.includes('giris'), { timeout: 15000 })
await page.goto(`${BASE}/panel/personel`, { waitUntil: 'networkidle2' })
await page.type('#search', 'Mehmet Kurye'); await text('Mehmet Kurye'); await new Promise((r) => setTimeout(r, 800))
await page.click('[aria-label="Mehmet Kurye evraklarını göster"]')
await text('Sabıka kaydı'); await new Promise((r) => setTimeout(r, 1000))
await page.screenshot({ path: OUT + '/evraklar.png' })
console.log('errors', errors); await browser.close()
