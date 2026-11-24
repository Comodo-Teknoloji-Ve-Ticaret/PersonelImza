export interface DocumentPageSpec {
  pageNumber: number
  category: 'İş Sözleşmesi' | 'KVKK & Gizlilik' | 'İSG & Güvenlik' | 'İç Yönetmelik & Disiplin' | 'Zimmet & Mali' | 'Özlük & Beyan'
  title: string
  legalReference: string
  clauses: string[]
  declarationText: string
}

export interface OnboardingPackageSpec {
  id: string
  name: string
  badge: string
  description: string
  pages: DocumentPageSpec[]
}

export interface PageApprovalState {
  pageNumber: number
  approved: boolean
  approvedAt?: string
  ipAddress?: string
  deviceInfo?: string
  readSeconds?: number
}

export interface EmployeeDossier {
  id: string
  token: string
  packageId: string
  packageName: string
  companyName: string
  employeeName: string
  tcNo: string
  phone: string
  email: string
  position: string
  department: string
  salary: string
  startDate: string
  workplaceBranch: string
  status: 'pending' | 'reading' | 'completed'
  createdAt: string
  completedAt?: string
  signatureDataUrl?: string
  verificationCode?: string
  approvals: PageApprovalState[]
}
