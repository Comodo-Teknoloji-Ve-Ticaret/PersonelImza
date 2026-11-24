import {
  ArrowLeft,
  ArrowRight,
  Check,
  CheckCheck,
  CheckCircle2,
  FileCheck2,
  FileText,
  Lock,
  Printer,
  Send,
  ShieldCheck,
  Sparkles,
  UserCheck,
} from 'lucide-react'
import { useState } from 'react'
import { renderClauseText } from '../data/onboardingPackages'
import type { EmployeeDossier, OnboardingPackageSpec } from '../types'
import SignatureCanvas from './SignatureCanvas'

interface Props {
  dossier: EmployeeDossier
  pkg: OnboardingPackageSpec
  onApprovePage: (pageNumber: number) => void
  onApproveAllPages: () => void
  onCompleteSigning: (signatureDataUrl: string) => void
  onOpenPrintModal: () => void
  onBackToEmployerPanel: () => void
}

export default function EmployeeSigningView({
  dossier,
  pkg,
  onApprovePage,
  onApproveAllPages,
  onCompleteSigning,
  onOpenPrintModal,
  onBackToEmployerPanel,
}: Props) {
  const totalPages = pkg.pages.length
  const approvedCount = dossier.approvals.filter((a) => a.approved).length
  const allPagesApproved = approvedCount === totalPages
  const progressPct = Math.round((approvedCount / Math.max(1, totalPages)) * 100)

  // Start at the first unapproved page, or page 1
  const firstUnapproved = dossier.approvals.find((a) => !a.approved)?.pageNumber ?? totalPages
  const [currentPageNum, setCurrentPageNum] = useState<number>(firstUnapproved)
  const [pageCheckbox, setPageCheckbox] = useState<boolean>(false)
  const [showFinalSignStep, setShowFinalSignStep] = useState<boolean>(allPagesApproved)
  const [signatureUrl, setSignatureUrl] = useState<string | null>(dossier.signatureDataUrl ?? null)
  const [finalConsent, setFinalConsent] = useState<boolean>(true)
  const [errorMsg, setErrorMsg] = useState<string | null>(null)

  const currentPage = pkg.pages.find((p) => p.pageNumber === currentPageNum) ?? pkg.pages[0]
  const currentApproval = dossier.approvals.find((a) => a.pageNumber === currentPageNum)
  const isCurrentApproved = Boolean(currentApproval?.approved)

  const handleSelectPage = (num: number) => {
    setShowFinalSignStep(false)
    setCurrentPageNum(num)
    const app = dossier.approvals.find((a) => a.pageNumber === num)
    setPageCheckbox(Boolean(app?.approved))
    setErrorMsg(null)
  }

  const handleApproveCurrentAndNext = () => {
    onApprovePage(currentPageNum)
    setErrorMsg(null)

    if (currentPageNum < totalPages) {
      const nextNum = currentPageNum + 1
      setCurrentPageNum(nextNum)
      const nextApp = dossier.approvals.find((a) => a.pageNumber === nextNum)
      setPageCheckbox(Boolean(nextApp?.approved))
    } else {
      setShowFinalSignStep(true)
    }
  }

  const handleApproveAll = () => {
    onApproveAllPages()
    setShowFinalSignStep(true)
    setErrorMsg(null)
  }

  const handleFinalSubmit = () => {
    if (!allPagesApproved) {
      setErrorMsg(`Lütfen önce tüm sayfaları (${approvedCount}/${totalPages}) onaylayın.`)
      return
    }
    if (!signatureUrl) {
      setErrorMsg('Lütfen imza alanına parmağınızla/fareyle imzanızı çizin veya "Otomatik Kaligrafik İmza" butonuna basın.')
      return
    }
    if (!finalConsent) {
      setErrorMsg('Lütfen nihai beyan kutucuğunu işaretleyin.')
      return
    }
    onCompleteSigning(signatureUrl)
  }

  return (
    <div className="emp-portal">
      {/* Top sticky bar */}
      <header className="emp-topbar">
        <div className="emp-topbar-left">
          <button className="btn btn-sm btn-ghost" onClick={onBackToEmployerPanel} title="İşveren Yönetim Paneline Dön">
            <ArrowLeft size={16} /> İşveren Paneline Dön
          </button>
          <div className="emp-brand-divider" />
          <div>
            <div className="emp-company-title">{dossier.companyName}</div>
            <div className="emp-user-sub">
              <UserCheck size={13} /> <b>{dossier.employeeName}</b> ({dossier.position}) · Dijital İşe Giriş Onay Portalı
            </div>
          </div>
        </div>

        <div className="emp-topbar-right">
          <div className="emp-prog-info">
            <span>
              Onaylanan Evrak: <b>{approvedCount} / {totalPages} Sayfa</b> ({progressPct}%)
            </span>
            <div className="emp-prog-track">
              <div className="emp-prog-fill" style={{ width: `${progressPct}%` }} />
            </div>
          </div>

          {!allPagesApproved && (
            <button className="btn btn-sm btn-accent-soft" onClick={handleApproveAll}>
              <CheckCheck size={15} /> Tüm {totalPages} Sayfayı Hızlı Onayla
            </button>
          )}

          {allPagesApproved && dossier.status !== 'completed' && (
            <button className="btn btn-sm btn-primary" onClick={() => setShowFinalSignStep(true)}>
              <Sparkles size={15} /> İmza Adımına Geç
            </button>
          )}

          <button className="btn btn-sm btn-outline" onClick={onOpenPrintModal}>
            <Printer size={15} /> Tüm {totalPages} Sayfayı Gör / PDF
          </button>
        </div>
      </header>

      <div className="emp-workspace">
        {/* Sidebar: 30 pages list */}
        <aside className="emp-sidebar">
          <div className="emp-sidebar-head">
            <b>İşe Giriş Evrak Listesi ({totalPages} Sayfa)</b>
            <span>Her sayfayı okuyup onaylayın</span>
          </div>
          <div className="emp-page-list">
            {pkg.pages.map((p) => {
              const app = dossier.approvals.find((a) => a.pageNumber === p.pageNumber)
              const active = !showFinalSignStep && currentPageNum === p.pageNumber
              return (
                <button
                  key={p.pageNumber}
                  className={`emp-page-item ${active ? 'active' : ''} ${app?.approved ? 'done' : ''}`}
                  onClick={() => handleSelectPage(p.pageNumber)}
                >
                  <span className="emp-page-num">
                    {app?.approved ? <Check size={13} /> : p.pageNumber}
                  </span>
                  <div className="emp-page-meta">
                    <div className="emp-page-title">Sayfa {p.pageNumber}: {p.title}</div>
                    <div className="emp-page-cat">
                      {p.category} · {app?.approved ? `Onaylandı (${app.approvedAt?.split(' ')[1] ?? '✓'})` : 'Onay Bekliyor'}
                    </div>
                  </div>
                </button>
              )
            })}
          </div>

          <div className="emp-sidebar-foot">
            <button
              className={`emp-final-step-btn ${showFinalSignStep ? 'active' : ''} ${allPagesApproved ? 'ready' : ''}`}
              onClick={() => setShowFinalSignStep(true)}
            >
              <ShieldCheck size={18} />
              <div>
                <b>Son Adım: Islak / Dijital İmza</b>
                <span>{allPagesApproved ? 'Tüm sayfalar onaylandı · İmzaya hazır' : `${totalPages - approvedCount} sayfa daha onaylanmalı`}</span>
              </div>
            </button>
          </div>
        </aside>

        {/* Main reading or final signing area */}
        <main className="emp-main">
          {dossier.status === 'completed' && showFinalSignStep ? (
            <div className="completed-hero-card">
              <div className="completed-icon-ring">
                <CheckCircle2 size={46} />
              </div>
              <h2>Tebrikler {dossier.employeeName}, {totalPages} Sayfalık İşe Giriş Evraklarınız Tamamlandı!</h2>
              <p className="muted">
                Tüm sayfalar için <b>"Okudum, anladım, onaylıyorum"</b> beyanınız ve dijital ıslak imzanız zaman damgalı olarak <b>{dossier.companyName}</b> İnsan Kaynakları sistemine kaydedilmiştir. Sıfır kağıt israfıyla özlük dosyanız oluşturuldu.
              </p>

              <div className="completed-meta-grid">
                <div><span>Personel Ad Soyad</span><b>{dossier.employeeName}</b></div>
                <div><span>T.C. Kimlik No</span><b>{dossier.tcNo}</b></div>
                <div><span>Onaylanan Sayfa</span><b>{totalPages} / {totalPages} Sayfa (%100)</b></div>
                <div><span>Resmi Doğrulama Kodu</span><b>{dossier.verificationCode}</b></div>
              </div>

              {dossier.signatureDataUrl && (
                <div className="completed-sig-preview">
                  <span>Her Sayfaya Basılan Kayıtlı İmzanız:</span>
                  <img src={dossier.signatureDataUrl} alt="Personel İmzası" />
                </div>
              )}

              <div className="row-gap-center">
                <button className="btn btn-primary btn-lg" onClick={onOpenPrintModal}>
                  <Printer size={18} /> İmzalı {totalPages} Sayfalık Özlük Dosyasını Görüntüle / PDF İndir
                </button>
                <button className="btn btn-outline btn-lg" onClick={() => setShowFinalSignStep(false)}>
                  <FileText size={18} /> Evrak Sayfalarını Tekrar İncele
                </button>
              </div>
            </div>
          ) : showFinalSignStep ? (
            <div className="final-sign-card">
              <div className="final-sign-head">
                <span className="badge badge-success">
                  <CheckCircle2 size={14} /> {approvedCount} / {totalPages} Sayfa Okundu ve Onaylandı
                </span>
                <h2>Son Adım: Dijital Islak İmza ve Resmi Teslim Onayı</h2>
                <p className="muted">
                  Aşağıdaki alana atacağınız imza, az önce tek tek onayladığınız <b>{totalPages} sayfalık işe giriş evraklarının her bir sayfasının altına</b> zaman damgası ve doğrulama koduyla birlikte basılacaktır.
                </p>
              </div>

              {!allPagesApproved && (
                <div className="alert-warn">
                  <div>
                    <b>Henüz onaylanmamış {totalPages - approvedCount} sayfa bulunuyor!</b>
                    <p>İmzayı tamamlamadan önce kalan sayfaları tek tek veya aşağıdaki butonla topluca onaylayabilirsiniz.</p>
                  </div>
                  <button className="btn btn-sm btn-primary" onClick={handleApproveAll}>
                    <CheckCheck size={15} /> Kalan {totalPages - approvedCount} Sayfayı Şimdi Onayla
                  </button>
                </div>
              )}

              <SignatureCanvas
                employeeName={dossier.employeeName}
                value={signatureUrl}
                onChange={setSignatureUrl}
              />

              <label className="consent-check-card">
                <input
                  type="checkbox"
                  checked={finalConsent}
                  onChange={(e) => setFinalConsent(e.target.checked)}
                />
                <div>
                  <b>Resmi Personel Beyanı ({dossier.employeeName} - T.C. {dossier.tcNo}):</b>
                  <p>
                    {dossier.companyName} tarafından tarafıma gönderilen {totalPages} sayfalık işe giriş sözleşmesi, İSG talimatnamesi, KVKK metni, zimmet ve iç yönetmelik sayfalarının tamamını okuduğumu, her sayfayı ayrı ayrı onayladığımı ve yukarıdaki imzanın şahsıma ait olduğunu kabul ve beyan ederim.
                  </p>
                </div>
              </label>

              {errorMsg && <div className="alert-error">{errorMsg}</div>}

              <div className="final-sign-actions">
                <button className="btn btn-ghost" onClick={() => setShowFinalSignStep(false)}>
                  <ArrowLeft size={16} /> Sayfalara Geri Dön
                </button>
                <button className="btn btn-primary btn-lg" onClick={handleFinalSubmit}>
                  <Send size={18} /> {totalPages} Sayfayı İmzala ve İşverene Gönder
                </button>
              </div>
            </div>
          ) : (
            /* Single A4 Page Reader & Per-Page "Okudum Onaylıyorum" Action Bar */
            <div className="reader-container">
              <div className="reader-nav-top">
                <button
                  className="btn btn-sm btn-outline"
                  disabled={currentPageNum <= 1}
                  onClick={() => handleSelectPage(currentPageNum - 1)}
                >
                  <ArrowLeft size={15} /> Önceki Sayfa
                </button>
                <div className="reader-page-indicator">
                  <span className="badge badge-accent">{currentPage.category}</span>
                  <b>SAYFA {currentPageNum} / {totalPages}</b>
                  {isCurrentApproved ? (
                    <span className="badge badge-success">
                      <Check size={13} /> Bu Sayfa Onaylandı ({currentApproval?.approvedAt})
                    </span>
                  ) : (
                    <span className="badge badge-warning">Okuma & Onay Bekliyor</span>
                  )}
                </div>
                <button
                  className="btn btn-sm btn-outline"
                  disabled={currentPageNum >= totalPages}
                  onClick={() => handleSelectPage(currentPageNum + 1)}
                >
                  Sonraki Sayfa <ArrowRight size={15} />
                </button>
              </div>

              {/* A4 Sheet Representation */}
              <article className="a4-reader-sheet">
                <div className="a4-header">
                  <div>
                    <div className="a4-company">{dossier.companyName}</div>
                    <div className="a4-sub">İNSAN KAYNAKLARI VE ÖZLÜK İŞLERİ MÜDÜRLÜĞÜ — RESMİ İŞE GİRİŞ EVRAKI</div>
                  </div>
                  <div className="a4-badge-box">
                    <span className="a4-page-num">SAYFA {currentPage.pageNumber} / {totalPages}</span>
                    <span className="a4-cat">{currentPage.category}</span>
                  </div>
                </div>

                <div className="a4-emp-strip">
                  <div><b>Personel Adı:</b> {dossier.employeeName}</div>
                  <div><b>T.C. Kimlik No:</b> {dossier.tcNo}</div>
                  <div><b>Görev / Pozisyon:</b> {dossier.position}</div>
                  <div><b>Ücret:</b> {dossier.salary}</div>
                  <div><b>İşe Başlama:</b> {dossier.startDate}</div>
                  <div><b>Şube:</b> {dossier.workplaceBranch}</div>
                </div>

                <h1 className="a4-doc-title">{currentPage.title}</h1>
                <div className="a4-legal-ref">
                  <Lock size={13} /> Yasal Dayanak: {currentPage.legalReference}
                </div>

                <div className="a4-clauses">
                  {currentPage.clauses.map((clause, idx) => (
                    <p key={idx}>{renderClauseText(clause, dossier)}</p>
                  ))}
                </div>

                {/* Live Stamp Preview inside the A4 Page */}
                <div className={`a4-live-stamp ${isCurrentApproved ? 'approved' : 'pending'}`}>
                  <div>
                    <div className="stamp-label">SAYFA {currentPage.pageNumber} / {totalPages} PERSONEL ONAY DURUMU</div>
                    <div className="stamp-declaration">"{currentPage.declarationText}"</div>
                  </div>
                  {isCurrentApproved ? (
                    <div className="stamp-badge-ok">
                      <FileCheck2 size={18} />
                      <div>
                        <b>OKUDUM, ANLADIM, ONAYLIYORUM</b>
                        <span>{dossier.employeeName} · {currentApproval?.approvedAt}</span>
                      </div>
                    </div>
                  ) : (
                    <div className="stamp-badge-wait">Aşağıdan Onaylayınız</div>
                  )}
                </div>
              </article>

              {/* Sticky Bottom Per-Page Approval Bar */}
              <div className="page-approval-bar">
                <label className="page-check-label">
                  <input
                    type="checkbox"
                    checked={isCurrentApproved || pageCheckbox}
                    onChange={(e) => setPageCheckbox(e.target.checked)}
                  />
                  <span>
                    <b>Sayfa {currentPageNum}/{totalPages}:</b> "{currentPage.declarationText}"
                  </span>
                </label>

                <div className="page-approval-buttons">
                  <button
                    className="btn btn-primary btn-lg"
                    onClick={handleApproveCurrentAndNext}
                  >
                    <CheckCircle2 size={18} />
                    {isCurrentApproved
                      ? currentPageNum < totalPages
                        ? `Onaylandı · Sonraki Sayfaya Geç (${currentPageNum + 1}/${totalPages})`
                        : 'Onaylandı · İmza Adımına Geç'
                      : currentPageNum < totalPages
                        ? `Okudum, Onaylıyorum ve Sayfa ${currentPageNum + 1}'e Geç`
                        : 'Okudum, Onaylıyorum ve İmza Adımına Geç'}
                  </button>
                </div>
              </div>
            </div>
          )}
        </main>
      </div>
    </div>
  )
}
