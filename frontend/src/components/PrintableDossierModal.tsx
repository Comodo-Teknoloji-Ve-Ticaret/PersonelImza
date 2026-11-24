import { CheckCircle2, FileCheck2, Printer, ShieldCheck, X } from 'lucide-react'
import { renderClauseText } from '../data/onboardingPackages'
import type { EmployeeDossier, OnboardingPackageSpec } from '../types'

interface Props {
  dossier: EmployeeDossier
  pkg: OnboardingPackageSpec
  onClose: () => void
}

export default function PrintableDossierModal({ dossier, pkg, onClose }: Props) {
  return (
    <div className="modal-backdrop">
      <div className="print-modal">
        <div className="print-modal-head no-print">
          <div>
            <h3>
              <FileCheck2 size={20} /> {dossier.employeeName} — İmzalı Özlük Dosyası ({pkg.pages.length} Sayfa)
            </h3>
            <p className="muted-sm">
              Doğrulama Kodu: <b>{dossier.verificationCode ?? 'ONAY BEKLİYOR'}</b> · Tüm sayfalarda personel onay damgası ve ıslak/elektronik imza yer alır.
            </p>
          </div>
          <div className="row-gap">
            <button className="btn btn-primary" onClick={() => window.print()}>
              <Printer size={16} /> Tüm {pkg.pages.length} Sayfayı PDF İndir / Yazdır
            </button>
            <button className="btn btn-ghost" onClick={onClose}>
              <X size={18} /> Kapat
            </button>
          </div>
        </div>

        <div className="print-pages-container">
          {pkg.pages.map((page) => {
            const approval = dossier.approvals.find((a) => a.pageNumber === page.pageNumber)
            return (
              <div key={page.pageNumber} className="a4-sheet">
                <div className="a4-header">
                  <div>
                    <div className="a4-company">{dossier.companyName}</div>
                    <div className="a4-sub">İNSAN KAYNAKLARI — İŞE GİRİŞ ÖZLÜK DOSYASI EVRAKI</div>
                  </div>
                  <div className="a4-badge-box">
                    <span className="a4-page-num">SAYFA {page.pageNumber} / {pkg.pages.length}</span>
                    <span className="a4-cat">{page.category}</span>
                  </div>
                </div>

                <div className="a4-emp-strip">
                  <div><b>Personel:</b> {dossier.employeeName}</div>
                  <div><b>T.C. Kimlik:</b> {dossier.tcNo}</div>
                  <div><b>Görev:</b> {dossier.position}</div>
                  <div><b>Başlangıç:</b> {dossier.startDate}</div>
                </div>

                <h4 className="a4-doc-title">{page.title}</h4>
                <div className="a4-legal-ref">Yasal Dayanak: {page.legalReference}</div>

                <div className="a4-clauses">
                  {page.clauses.map((cl, idx) => (
                    <p key={idx}>{renderClauseText(cl, dossier)}</p>
                  ))}
                </div>

                <div className="a4-declaration-box">
                  <CheckCircle2 size={18} className={approval?.approved ? 'ico-green' : 'ico-muted'} />
                  <div>
                    <b>PERSONEL SAYFA ONAY BEYANI:</b>
                    <p>"{page.declarationText}"</p>
                  </div>
                </div>

                <div className="a4-footer-signatures">
                  <div className="a4-sig-col">
                    <span className="a4-sig-label">İŞVEREN / YETKİLİ KAŞE & ONAY</span>
                    <div className="a4-employer-stamp">
                      <b>{dossier.companyName}</b>
                      <span>Dijital Özlük Arşiv Sistemi</span>
                      <span>Dosya No: #{dossier.id.toUpperCase()}</span>
                    </div>
                  </div>

                  <div className="a4-sig-col">
                    <span className="a4-sig-label">PERSONEL OKUDUM / ONAYLIYORUM İMZASI</span>
                    {approval?.approved ? (
                      <div className="a4-employee-stamp">
                        <div className="a4-handwritten-ok">"Okudum, Anladım, Onaylıyorum"</div>
                        {dossier.signatureDataUrl && (
                          <img src={dossier.signatureDataUrl} alt="Personel İmzası" className="a4-sig-img" />
                        )}
                        <div className="a4-meta-line">
                          <ShieldCheck size={13} /> {dossier.employeeName} · Onay: {approval.approvedAt} · IP: {approval.ipAddress ?? 'Doğrulandı'}
                        </div>
                      </div>
                    ) : (
                      <div className="a4-pending-stamp">Henüz Onaylanmadı</div>
                    )}
                  </div>
                </div>
              </div>
            )
          })}
        </div>
      </div>
    </div>
  )
}
