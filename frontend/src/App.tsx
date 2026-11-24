import {
  BookOpen,
  CheckCircle2,
  Clock,
  Copy,
  ExternalLink,
  FileCheck2,
  FileSpreadsheet,
  FileText,
  Leaf,
  Link2,
  MessageCircle,
  PenTool,
  Plus,
  Printer,
  RotateCcw,
  Search,
  Send,
  ShieldCheck,
  Sparkles,
  Users,
  X,
} from 'lucide-react'
import { useEffect, useMemo, useState } from 'react'
import EmployeeSigningView from './components/EmployeeSigningView'
import PrintableDossierModal from './components/PrintableDossierModal'
import { INITIAL_DOSSIERS, ONBOARDING_PACKAGES } from './data/onboardingPackages'
import type { EmployeeDossier, OnboardingPackageSpec } from './types'

const STORAGE_KEY_DOSSIERS = 'comodo_personel_imza_dossiers_v1'
const STORAGE_KEY_PACKAGES = 'comodo_personel_imza_packages_v1'

function loadDossiers(): EmployeeDossier[] {
  try {
    const raw = localStorage.getItem(STORAGE_KEY_DOSSIERS)
    if (!raw) return INITIAL_DOSSIERS
    const parsed = JSON.parse(raw) as EmployeeDossier[]
    return Array.isArray(parsed) && parsed.length > 0 ? parsed : INITIAL_DOSSIERS
  } catch {
    return INITIAL_DOSSIERS
  }
}

function loadPackages(): OnboardingPackageSpec[] {
  try {
    const raw = localStorage.getItem(STORAGE_KEY_PACKAGES)
    if (!raw) return ONBOARDING_PACKAGES
    const parsed = JSON.parse(raw) as OnboardingPackageSpec[]
    return Array.isArray(parsed) && parsed.length > 0 ? parsed : ONBOARDING_PACKAGES
  } catch {
    return ONBOARDING_PACKAGES
  }
}

function nowFormattedTr(): string {
  const d = new Date()
  return d.toLocaleString('tr-TR', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  })
}

export default function App() {
  const [dossiers, setDossiers] = useState<EmployeeDossier[]>(loadDossiers)
  const [packages, setPackages] = useState<OnboardingPackageSpec[]>(loadPackages)
  const [hash, setHash] = useState<string>(() => window.location.hash || '#panel')
  const [search, setSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState<'all' | 'completed' | 'reading' | 'pending'>('all')
  const [showNewModal, setShowNewModal] = useState(false)
  const [shareDossier, setShareDossier] = useState<EmployeeDossier | null>(null)
  const [printDossier, setPrintDossier] = useState<EmployeeDossier | null>(null)
  const [toastMsg, setToastMsg] = useState<string | null>(null)
  const [selectedTemplateId, setSelectedTemplateId] = useState<string>('pkg_30_tam')

  // New employee form state
  const [form, setForm] = useState({
    companyName: 'Comodo Teknoloji ve Ticaret A.Ş.',
    employeeName: '',
    tcNo: '',
    phone: '',
    email: '',
    position: '',
    department: 'Operasyon & Saha',
    salary: '45.000 ₺ (Net)',
    startDate: new Date().toISOString().slice(0, 10),
    workplaceBranch: 'Antalya Merkez Şube',
    packageId: 'pkg_30_tam',
  })

  useEffect(() => {
    try {
      localStorage.setItem(STORAGE_KEY_DOSSIERS, JSON.stringify(dossiers))
    } catch {
      // ignore storage quota errors
    }
  }, [dossiers])

  useEffect(() => {
    try {
      localStorage.setItem(STORAGE_KEY_PACKAGES, JSON.stringify(packages))
    } catch {
      // ignore
    }
  }, [packages])

  useEffect(() => {
    const onHashChange = () => setHash(window.location.hash || '#panel')
    window.addEventListener('hashchange', onHashChange)
    return () => window.removeEventListener('hashchange', onHashChange)
  }, [])

  const showToast = (msg: string) => {
    setToastMsg(msg)
    setTimeout(() => setToastMsg(null), 3200)
  }

  const navigate = (newHash: string) => {
    window.location.hash = newHash
    setHash(newHash)
  }

  const getSignUrl = (token: string) => {
    const base = `${window.location.origin}${window.location.pathname}`
    return `${base}#imza/${token}`
  }

  // Check if current route is employee signing link: #imza/<token> or #/imza/<token>
  const activeSigningToken = useMemo(() => {
    const cleaned = hash.replace(/^#\/?/, '')
    if (cleaned.startsWith('imza/')) {
      return cleaned.slice('imza/'.length)
    }
    return null
  }, [hash])

  const activeTab = useMemo(() => {
    const cleaned = hash.replace(/^#\/?/, '')
    if (cleaned === 'sablonlar') return 'sablonlar'
    return 'panel'
  }, [hash])

  // Handlers for employee signing flow
  const handleApprovePage = (dossierId: string, pageNumber: number) => {
    const stamp = nowFormattedTr()
    setDossiers((prev) =>
      prev.map((d) => {
        if (d.id !== dossierId) return d
        const nextApprovals = d.approvals.map((a) =>
          a.pageNumber === pageNumber
            ? {
                ...a,
                approved: true,
                approvedAt: a.approvedAt ?? stamp,
                ipAddress: a.ipAddress ?? '176.88.42.195',
                deviceInfo: a.deviceInfo ?? 'Mobil Tarayıcı · Doğrulandı',
                readSeconds: a.readSeconds ?? 24,
              }
            : a
        )
        return {
          ...d,
          status: d.status === 'completed' ? 'completed' : 'reading',
          approvals: nextApprovals,
        }
      })
    )
    showToast(`Sayfa ${pageNumber} için "Okudum, Onaylıyorum" kaydı alındı.`)
  }

  const handleApproveAllPages = (dossierId: string) => {
    const stamp = nowFormattedTr()
    setDossiers((prev) =>
      prev.map((d) => {
        if (d.id !== dossierId) return d
        return {
          ...d,
          status: d.status === 'completed' ? 'completed' : 'reading',
          approvals: d.approvals.map((a) => ({
            ...a,
            approved: true,
            approvedAt: a.approvedAt ?? stamp,
            ipAddress: a.ipAddress ?? '176.88.42.195',
            deviceInfo: a.deviceInfo ?? 'Hızlı Onay · Doğrulandı',
            readSeconds: a.readSeconds ?? 15,
          })),
        }
      })
    )
    showToast('Tüm sayfalar "Okudum, Anladım, Onaylıyorum" olarak işaretlendi.')
  }

  const handleCompleteSigning = (dossierId: string, signatureDataUrl: string) => {
    const stamp = nowFormattedTr()
    const randomHash = 'TR-IMZA-' + Math.random().toString(16).slice(2, 10).toUpperCase() + Math.random().toString(16).slice(2, 6).toUpperCase()
    setDossiers((prev) =>
      prev.map((d) => {
        if (d.id !== dossierId) return d
        return {
          ...d,
          status: 'completed',
          completedAt: new Date().toISOString(),
          signatureDataUrl,
          verificationCode: d.verificationCode ?? randomHash,
          approvals: d.approvals.map((a) => ({
            ...a,
            approved: true,
            approvedAt: a.approvedAt ?? stamp,
            ipAddress: a.ipAddress ?? '176.88.42.195',
          })),
        }
      })
    )
    showToast('İşe giriş evrakları imzalandı ve işveren paneline kaydedildi!')
  }

  const handleCreateNewDossier = (e: React.FormEvent) => {
    e.preventDefault()
    if (!form.employeeName.trim() || !form.tcNo.trim()) {
      showToast('Lütfen personel Ad Soyad ve T.C. Kimlik No alanlarını doldurun.')
      return
    }
    const pkg = packages.find((p) => p.id === form.packageId) ?? packages[0]
    const slugName = form.employeeName
      .toLocaleLowerCase('tr-TR')
      .replace(/[^a-z0-9ğüşıöç]+/g, '-')
      .replace(/^-+|-+$/g, '')
    const token = `imza-${slugName}-${Math.random().toString(36).slice(2, 7)}`
    const newDossier: EmployeeDossier = {
      id: 'dos_' + Math.random().toString(36).slice(2, 8),
      token,
      packageId: pkg.id,
      packageName: pkg.name,
      companyName: form.companyName.trim() || 'Comodo Teknoloji ve Ticaret A.Ş.',
      employeeName: form.employeeName.trim(),
      tcNo: form.tcNo.trim(),
      phone: form.phone.trim() || '0532 000 00 00',
      email: form.email.trim() || 'personel@firma.com',
      position: form.position.trim() || 'Uzman Personel',
      department: form.department.trim() || 'Operasyon',
      salary: form.salary.trim() || '45.000 ₺',
      startDate: form.startDate,
      workplaceBranch: form.workplaceBranch.trim() || 'Merkez Şube',
      status: 'pending',
      createdAt: new Date().toISOString(),
      approvals: pkg.pages.map((p) => ({
        pageNumber: p.pageNumber,
        approved: false,
      })),
    }

    setDossiers((prev) => [newDossier, ...prev])
    setShowNewModal(false)
    setShareDossier(newDossier)
    setForm((prev) => ({ ...prev, employeeName: '', tcNo: '', phone: '', email: '', position: '' }))
    showToast(`${newDossier.employeeName} için ${pkg.pages.length} sayfalık imza linki oluşturuldu!`)
  }

  const handleResetDemo = () => {
    setDossiers(INITIAL_DOSSIERS)
    setPackages(ONBOARDING_PACKAGES)
    localStorage.removeItem(STORAGE_KEY_DOSSIERS)
    localStorage.removeItem(STORAGE_KEY_PACKAGES)
    showToast('Demo verileri ilk haline sıfırlandı.')
  }

  // Metrics Calculation
  const stats = useMemo(() => {
    const totalDossiers = dossiers.length
    const completedDossiers = dossiers.filter((d) => d.status === 'completed').length
    const totalPagesAll = dossiers.reduce((sum, d) => sum + d.approvals.length, 0)
    const approvedPagesAll = dossiers.reduce((sum, d) => sum + d.approvals.filter((a) => a.approved).length, 0)
    // Assume each 30-page dossier saves 30 A4 sheets + printing/toner/folder cost (~95 TL per employee) and 35 minutes of HR time
    const savedPaperSheets = approvedPagesAll
    const savedCostTL = approvedPagesAll * 4.5
    const savedMinutes = Math.round(approvedPagesAll * 1.4)
    return {
      totalDossiers,
      completedDossiers,
      totalPagesAll,
      approvedPagesAll,
      savedPaperSheets,
      savedCostTL,
      savedMinutes,
    }
  }, [dossiers])

  const filteredDossiers = useMemo(() => {
    return dossiers.filter((d) => {
      if (statusFilter !== 'all' && d.status !== statusFilter) return false
      if (!search.trim()) return true
      const q = search.toLocaleLowerCase('tr-TR')
      return (
        d.employeeName.toLocaleLowerCase('tr-TR').includes(q) ||
        d.tcNo.includes(q) ||
        d.position.toLocaleLowerCase('tr-TR').includes(q) ||
        d.department.toLocaleLowerCase('tr-TR').includes(q)
      )
    })
  }, [dossiers, statusFilter, search])

  // If currently viewing an employee signing link (#imza/<token>)
  if (activeSigningToken) {
    const targetDossier = dossiers.find((d) => d.token === activeSigningToken)
    if (!targetDossier) {
      return (
        <div className="not-found-box">
          <h2>İmza Linki Bulunamadı</h2>
          <p>Bu bağlantı geçersiz veya süresi dolmuş olabilir.</p>
          <button className="btn btn-primary" onClick={() => navigate('#panel')}>
            İşveren Yönetim Paneline Git
          </button>
        </div>
      )
    }
    const targetPkg = packages.find((p) => p.id === targetDossier.packageId) ?? packages[0]
    return (
      <>
        {toastMsg && <div className="toast-banner">{toastMsg}</div>}
        <EmployeeSigningView
          dossier={targetDossier}
          pkg={targetPkg}
          onApprovePage={(pageNum) => handleApprovePage(targetDossier.id, pageNum)}
          onApproveAllPages={() => handleApproveAllPages(targetDossier.id)}
          onCompleteSigning={(sig) => handleCompleteSigning(targetDossier.id, sig)}
          onOpenPrintModal={() => setPrintDossier(targetDossier)}
          onBackToEmployerPanel={() => navigate('#panel')}
        />
        {printDossier && (
          <PrintableDossierModal
            dossier={printDossier}
            pkg={packages.find((p) => p.id === printDossier.packageId) ?? packages[0]}
            onClose={() => setPrintDossier(null)}
          />
        )}
      </>
    )
  }

  const activeTemplate = packages.find((p) => p.id === selectedTemplateId) ?? packages[0]

  return (
    <div className="app-shell">
      {toastMsg && <div className="toast-banner">{toastMsg}</div>}

      {/* Top Navigation */}
      <header className="top-navbar">
        <div className="brand-area" onClick={() => navigate('#panel')}>
          <div className="brand-logo">
            <PenTool size={20} />
          </div>
          <div>
            <div className="brand-title">Comodo Personel İmza</div>
            <div className="brand-subtitle">30 Sayfalık İşe Giriş Evraklarını Tek Linkle Okut & İmzala</div>
          </div>
        </div>

        <nav className="nav-tabs">
          <button
            className={`nav-tab ${activeTab === 'panel' ? 'active' : ''}`}
            onClick={() => navigate('#panel')}
          >
            <Users size={16} /> İşveren Personel Paneli
          </button>
          <button
            className={`nav-tab ${activeTab === 'sablonlar' ? 'active' : ''}`}
            onClick={() => navigate('#sablonlar')}
          >
            <BookOpen size={16} /> 30 Sayfalık Evrak Şablonları
          </button>
        </nav>

        <div className="nav-actions">
          <button className="btn btn-ghost btn-sm" onClick={handleResetDemo} title="Demo Verisini Sıfırla">
            <RotateCcw size={15} /> Sıfırla
          </button>
          <button className="btn btn-primary" onClick={() => setShowNewModal(true)}>
            <Plus size={17} /> Yeni İşçiye İmza Linki Gönder
          </button>
        </div>
      </header>

      <main className="main-content">
        {activeTab === 'panel' ? (
          <>
            {/* Hero Banner explaining how it works */}
            <section className="hero-banner">
              <div className="hero-banner-text">
                <span className="hero-pill">
                  <Sparkles size={14} /> Kağıt, Toner ve 30 Sayfa Tek Tek İmza Mesaisine Son
                </span>
                <h1>İşe Giren Personelinize Tek Link Gönderin, 30 Sayfayı Telefondan Onaylasın</h1>
                <p>
                  İş Sözleşmesi, İSG Talimatnamesi, KVKK Açık Rıza, Zimmet ve İç Yönetmelik dahil <b>30 sayfalık özlük dosyasını</b> işçinize WhatsApp/SMS ile gönderin. İşçi her sayfa için <b>"Okudum, anladım, onaylıyorum"</b> işaretleyip ekrana ıslak imzasını atsın; tüm sayfalar imzalı PDF olarak arşivinize düşsün.
                </p>
              </div>
              <div className="hero-banner-cta">
                <button className="btn btn-primary btn-lg" onClick={() => setShowNewModal(true)}>
                  <Send size={18} /> Yeni Personel Evrak Linki Oluştur
                </button>
                <button
                  className="btn btn-outline btn-lg"
                  onClick={() => {
                    const demo = dossiers.find((d) => d.status === 'reading') ?? dossiers[0]
                    if (demo) navigate(`#imza/${demo.token}`)
                  }}
                >
                  <ExternalLink size={17} /> İşçi İmza Ekranını Canlı Dene (30 Sayfa)
                </button>
              </div>
            </section>

            {/* 4 KPI Cards: Time & Paper Savings */}
            <section className="kpi-grid">
              <div className="kpi-card">
                <div className="kpi-icon blue"><FileCheck2 size={22} /></div>
                <div>
                  <span className="kpi-label">Personel Özlük Dosyaları</span>
                  <div className="kpi-value">{stats.completedDossiers} / {stats.totalDossiers} Tamamlandı</div>
                  <span className="kpi-sub">Aktif işe giriş evrak paketleri</span>
                </div>
              </div>

              <div className="kpi-card">
                <div className="kpi-icon purple"><FileSpreadsheet size={22} /></div>
                <div>
                  <span className="kpi-label">Tek Tek Onaylanan Sayfa</span>
                  <div className="kpi-value">{stats.approvedPagesAll} / {stats.totalPagesAll} Sayfa</div>
                  <span className="kpi-sub">Her sayfası zaman damgalı onay</span>
                </div>
              </div>

              <div className="kpi-card">
                <div className="kpi-icon green"><Leaf size={22} /></div>
                <div>
                  <span className="kpi-label">Kurtarılan Kağıt & Baskı Masrafı</span>
                  <div className="kpi-value">{stats.savedPaperSheets} Sayfa · ₺{stats.savedCostTL.toFixed(0)}</div>
                  <span className="kpi-sub">Kağıt, toner, klasör ve arşiv tasarrufu</span>
                </div>
              </div>

              <div className="kpi-card">
                <div className="kpi-icon amber"><Clock size={22} /></div>
                <div>
                  <span className="kpi-label">Kazanılan İşveren / İK Zamanı</span>
                  <div className="kpi-value">{stats.savedMinutes} Dakika</div>
                  <span className="kpi-sub">Başında bekleyip tek tek imzalatmaya son</span>
                </div>
              </div>
            </section>

            {/* Dossier Filter & Table */}
            <section className="panel-card">
              <div className="panel-card-head">
                <div>
                  <h2>Personel İşe Giriş Evrak & İmza Takip Listesi</h2>
                  <p className="muted-sm">
                    İşçiye gönderilen 30 sayfalık evrakların okunma durumunu canlı takip edin, linki WhatsApp ile paylaşın veya imzalı 30 sayfalık PDF çıktısını alın.
                  </p>
                </div>

                <div className="toolbar-controls">
                  <div className="search-input-wrap">
                    <Search size={16} />
                    <input
                      type="text"
                      placeholder="Personel adı, T.C. veya görev ara..."
                      value={search}
                      onChange={(e) => setSearch(e.target.value)}
                    />
                  </div>

                  <div className="filter-pills">
                    {([
                      ['all', `Tümü (${dossiers.length})`],
                      ['completed', `İmzalandı (${dossiers.filter((d) => d.status === 'completed').length})`],
                      ['reading', `Okunuyor (${dossiers.filter((d) => d.status === 'reading').length})`],
                      ['pending', `Bekliyor (${dossiers.filter((d) => d.status === 'pending').length})`],
                    ] as const).map(([key, label]) => (
                      <button
                        key={key}
                        className={`pill-btn ${statusFilter === key ? 'active' : ''}`}
                        onClick={() => setStatusFilter(key)}
                      >
                        {label}
                      </button>
                    ))}
                  </div>
                </div>
              </div>

              <div className="table-responsive">
                <table className="dossier-table">
                  <thead>
                    <tr>
                      <th>Personel & Kimlik</th>
                      <th>Görev / Departman</th>
                      <th>Evrak Paketi & Sayfa İlerlemesi</th>
                      <th>Durum</th>
                      <th className="text-right">İşveren Aksiyonları</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filteredDossiers.map((d) => {
                      const total = d.approvals.length
                      const approved = d.approvals.filter((a) => a.approved).length
                      const pct = Math.round((approved / Math.max(1, total)) * 100)
                      const pkg = packages.find((p) => p.id === d.packageId) ?? packages[0]

                      return (
                        <tr key={d.id}>
                          <td>
                            <div className="emp-cell">
                              <div className="emp-avatar">
                                {d.employeeName
                                  .split(' ')
                                  .map((n) => n[0])
                                  .join('')
                                  .slice(0, 2)}
                              </div>
                              <div>
                                <div className="emp-name">{d.employeeName}</div>
                                <div className="emp-sub">T.C. {d.tcNo} · {d.phone}</div>
                              </div>
                            </div>
                          </td>

                          <td>
                            <div className="emp-name">{d.position}</div>
                            <div className="emp-sub">{d.department} · Başlangıç: {d.startDate}</div>
                          </td>

                          <td style={{ minWidth: 230 }}>
                            <div className="prog-cell-top">
                              <b>{approved} / {total} Sayfa Onaylandı</b>
                              <span>%{pct}</span>
                            </div>
                            <div className="prog-bar-outer">
                              <div
                                className={`prog-bar-inner ${d.status}`}
                                style={{ width: `${pct}%` }}
                              />
                            </div>
                            <div className="emp-sub">{pkg.badge}</div>
                          </td>

                          <td>
                            {d.status === 'completed' ? (
                              <span className="status-badge completed">
                                <CheckCircle2 size={14} /> İmzalandı & Tamamlandı
                              </span>
                            ) : d.status === 'reading' ? (
                              <span className="status-badge reading">
                                <Clock size={14} /> Okuyor ({approved}. Sayfada)
                              </span>
                            ) : (
                              <span className="status-badge pending">
                                <Send size={14} /> Link Gönderildi · Bekliyor
                              </span>
                            )}
                            {d.verificationCode && (
                              <div className="emp-sub" style={{ marginTop: 4 }}>
                                Kod: <code>{d.verificationCode}</code>
                              </div>
                            )}
                          </td>

                          <td className="text-right">
                            <div className="action-btn-group">
                              <button
                                className="btn btn-sm btn-primary"
                                onClick={() => navigate(`#imza/${d.token}`)}
                                title="İşçinin gördüğü 30 sayfalık okuma ve onay ekranını aç"
                              >
                                <ExternalLink size={14} /> İşçi İmza Ekranı
                              </button>

                              <button
                                className="btn btn-sm btn-outline"
                                onClick={() => setShareDossier(d)}
                                title="İmza linkini kopyala veya WhatsApp ile işçiye gönder"
                              >
                                <Link2 size={14} /> Link Gönder
                              </button>

                              <button
                                className="btn btn-sm btn-outline"
                                onClick={() => setPrintDossier(d)}
                                title="Tüm 30 sayfayı imzalı olarak görüntüle veya PDF yazdır"
                              >
                                <Printer size={14} /> {total} Sayfa PDF
                              </button>
                            </div>
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
            </section>
          </>
        ) : (
          /* 30-Page Templates Inspector View (#sablonlar) */
          <section className="panel-card">
            <div className="panel-card-head">
              <div>
                <h2>İşe Giriş Evrak Şablonları ({activeTemplate.pages.length} Sayfa)</h2>
                <p className="muted-sm">
                  Personelinize gönderilen her bir sayfanın resmi maddelerini ve "Okudum, anladım, onaylıyorum" beyan metinlerini aşağıdan inceleyebilirsiniz.
                </p>
              </div>
              <div className="filter-pills">
                {packages.map((p) => (
                  <button
                    key={p.id}
                    className={`pill-btn ${selectedTemplateId === p.id ? 'active' : ''}`}
                    onClick={() => setSelectedTemplateId(p.id)}
                  >
                    {p.badge}
                  </button>
                ))}
              </div>
            </div>

            <div className="template-pages-grid">
              {activeTemplate.pages.map((p) => (
                <div key={p.pageNumber} className="template-page-card">
                  <div className="template-page-card-head">
                    <span className="template-page-number">SAYFA {p.pageNumber} / {activeTemplate.pages.length}</span>
                    <span className="badge badge-accent">{p.category}</span>
                  </div>
                  <h3>{p.title}</h3>
                  <div className="template-legal-ref">
                    <ShieldCheck size={13} /> {p.legalReference}
                  </div>
                  <div className="template-clauses-preview">
                    {p.clauses.map((c, i) => (
                      <p key={i}>{c}</p>
                    ))}
                  </div>
                  <div className="template-decl-footer">
                    <CheckCircle2 size={15} />
                    <span><b>Sayfa Onay Kutusu:</b> "{p.declarationText}"</span>
                  </div>
                </div>
              ))}
            </div>
          </section>
        )}
      </main>

      {/* Modal: Create New 30-Page Employee Signing Link */}
      {showNewModal && (
        <div className="modal-backdrop">
          <div className="modal-card">
            <div className="modal-head">
              <div>
                <h3>Yeni İşçiye Dijital İşe Giriş Evrak Paketi Gönder</h3>
                <p className="muted-sm">
                  Bilgileri girdiğinizde 30 sayfanın tamamı personel adına otomatik doldurulur ve tek kullanımlık onay linki üretilir.
                </p>
              </div>
              <button className="btn btn-ghost btn-sm" onClick={() => setShowNewModal(false)}>
                <X size={18} />
              </button>
            </div>

            <form onSubmit={handleCreateNewDossier} className="modal-body">
              <div className="form-group">
                <label>Gönderilecek Evrak Paketi Seçin</label>
                <div className="pkg-selector-grid">
                  {packages.map((p) => (
                    <button
                      type="button"
                      key={p.id}
                      className={`pkg-select-card ${form.packageId === p.id ? 'selected' : ''}`}
                      onClick={() => setForm({ ...form, packageId: p.id })}
                    >
                      <div className="pkg-select-top">
                        <b>{p.badge}</b>
                        <FileText size={16} />
                      </div>
                      <div className="pkg-select-name">{p.name}</div>
                      <p>{p.description}</p>
                    </button>
                  ))}
                </div>
              </div>

              <div className="form-grid-2">
                <div className="form-group">
                  <label>İşçi / Personel Adı Soyadı *</label>
                  <input
                    type="text"
                    required
                    placeholder="Örn: Mehmet Özkan"
                    value={form.employeeName}
                    onChange={(e) => setForm({ ...form, employeeName: e.target.value })}
                  />
                </div>
                <div className="form-group">
                  <label>T.C. Kimlik Numarası *</label>
                  <input
                    type="text"
                    required
                    maxLength={11}
                    placeholder="11 haneli T.C. Kimlik No"
                    value={form.tcNo}
                    onChange={(e) => setForm({ ...form, tcNo: e.target.value })}
                  />
                </div>
              </div>

              <div className="form-grid-2">
                <div className="form-group">
                  <label>Cep Telefonu (WhatsApp / SMS Linki İçin)</label>
                  <input
                    type="text"
                    placeholder="0532 000 00 00"
                    value={form.phone}
                    onChange={(e) => setForm({ ...form, phone: e.target.value })}
                  />
                </div>
                <div className="form-group">
                  <label>Görev / Pozisyon Unvanı</label>
                  <input
                    type="text"
                    placeholder="Örn: Satış Danışmanı / Teknisyen / Uzman"
                    value={form.position}
                    onChange={(e) => setForm({ ...form, position: e.target.value })}
                  />
                </div>
              </div>

              <div className="form-grid-3">
                <div className="form-group">
                  <label>Departman</label>
                  <input
                    type="text"
                    value={form.department}
                    onChange={(e) => setForm({ ...form, department: e.target.value })}
                  />
                </div>
                <div className="form-group">
                  <label>Aylık Ücret / Maaş</label>
                  <input
                    type="text"
                    value={form.salary}
                    onChange={(e) => setForm({ ...form, salary: e.target.value })}
                  />
                </div>
                <div className="form-group">
                  <label>İşe Başlama Tarihi</label>
                  <input
                    type="date"
                    value={form.startDate}
                    onChange={(e) => setForm({ ...form, startDate: e.target.value })}
                  />
                </div>
              </div>

              <div className="form-grid-2">
                <div className="form-group">
                  <label>İşveren Firma Unvanı (Evrak Başlığı)</label>
                  <input
                    type="text"
                    value={form.companyName}
                    onChange={(e) => setForm({ ...form, companyName: e.target.value })}
                  />
                </div>
                <div className="form-group">
                  <label>Görev Yapacağı Şube / İşyeri</label>
                  <input
                    type="text"
                    value={form.workplaceBranch}
                    onChange={(e) => setForm({ ...form, workplaceBranch: e.target.value })}
                  />
                </div>
              </div>

              <div className="modal-foot">
                <button type="button" className="btn btn-ghost" onClick={() => setShowNewModal(false)}>
                  Vazgeç
                </button>
                <button type="submit" className="btn btn-primary btn-lg">
                  <Send size={17} /> Evrakları Hazırla ve İmza Linkini Üret
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal: Share Link via WhatsApp / Copy / Open directly */}
      {shareDossier && (
        <div className="modal-backdrop">
          <div className="modal-card modal-sm">
            <div className="modal-head">
              <div>
                <h3>Personel İmza Linki Hazır · {shareDossier.employeeName}</h3>
                <p className="muted-sm">
                  {shareDossier.approvals.length} sayfalık işe giriş evrakları personel bilgisiyle dolduruldu.
                </p>
              </div>
              <button className="btn btn-ghost btn-sm" onClick={() => setShareDossier(null)}>
                <X size={18} />
              </button>
            </div>

            <div className="modal-body">
              <p className="muted-sm">
                Aşağıdaki linki işçinize WhatsApp veya SMS ile gönderin. İşçi linke tıkladığında <b>{shareDossier.approvals.length} sayfanın tamamını</b> sırayla okuyup her sayfa için <b>"Okudum, anladım, onaylıyorum"</b> yaparak imzalayacaktır:
              </p>

              <div className="share-url-box">
                <code>{getSignUrl(shareDossier.token)}</code>
                <button
                  className="btn btn-sm btn-outline"
                  onClick={() => {
                    navigator.clipboard?.writeText(getSignUrl(shareDossier.token))
                    showToast('İmza linki panoya kopyalandı!')
                  }}
                >
                  <Copy size={14} /> Kopyala
                </button>
              </div>

              <div className="share-buttons-stack">
                <button
                  className="btn btn-whatsapp btn-lg"
                  onClick={() => {
                    const url = getSignUrl(shareDossier.token)
                    const text = `Merhaba ${shareDossier.employeeName}, ${shareDossier.companyName} işe giriş süreciniz kapsamında ${shareDossier.approvals.length} sayfalık işe giriş evraklarınız hazırlandı. Lütfen aşağıdaki bağlantıya tıklayarak her sayfayı okuyup dijital olarak onaylayın ve imzalayın:\n\n${url}`
                    window.open(`https://wa.me/?text=${encodeURIComponent(text)}`, '_blank', 'noopener')
                  }}
                >
                  <MessageCircle size={18} /> WhatsApp ile İşçiye Gönder
                </button>

                <button
                  className="btn btn-primary btn-lg"
                  onClick={() => {
                    const tok = shareDossier.token
                    setShareDossier(null)
                    navigate(`#imza/${tok}`)
                  }}
                >
                  <ExternalLink size={18} /> İşçinin Göreceği İmza Ekranını Şimdi Aç
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Printable All-30-Pages Signed Dossier Modal */}
      {printDossier && (
        <PrintableDossierModal
          dossier={printDossier}
          pkg={packages.find((p) => p.id === printDossier.packageId) ?? packages[0]}
          onClose={() => setPrintDossier(null)}
        />
      )}
    </div>
  )
}
