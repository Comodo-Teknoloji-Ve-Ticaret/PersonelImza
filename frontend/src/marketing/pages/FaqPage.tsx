import { faqs } from '../../site/config'
import { CtaBand, FaqList, PageHero, Section } from '../components/Blocks'

export function FaqPage() {
  return (
    <>
      <PageHero eyebrow="SSS" title="Sıkça sorulan sorular" intro="Hukuki geçerlilik, mobil imza, KVKK, delil kaydı ve kurulum hakkında en çok sorulanlar." />
      <Section title="Sorular ve cevaplar"><FaqList items={faqs} /></Section>
      <CtaBand />
    </>
  )
}
