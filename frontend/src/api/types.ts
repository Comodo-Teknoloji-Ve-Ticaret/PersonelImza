export type Role = 'PlatformAdmin' | 'Owner' | 'HrManager' | 'Viewer'
export type Method = 'Approval' | 'SmsOtp' | 'MobileSignature' | 'ESignature' | 'WetSignature'
export type ProcessStatus = 'Sent' | 'Opened' | 'InProgress' | 'AwaitingEmployer' | 'Completed' | 'Cancelled' | 'Rejected'
export type Source = 'Text' | 'Pdf'
export type FileKind = 'Dossier' | 'DocumentPdf' | 'WetPhoto' | 'WetScanPdf'
export interface FileItem { id: string; kind: FileKind; fileName: string; contentType: string; size: number; sha256: string; createdAt: string }
export type DocStatus = 'Pending' | 'AwaitingEmployer' | 'Completed' | 'Rejected'
export type SignReqStatus = 'Pending' | 'Signed' | 'Rejected' | 'Expired' | 'Failed'

export interface User {
  id: string; userName: string; fullName: string; phone: string | null; title: string | null; role: Role; canCountersign: boolean
  hasNationalId: boolean; isActive: boolean; twoFactorEnabled: boolean; lastLoginAt: string | null; lockoutEnd: string | null
  mustChangePassword: boolean; companyId: string | null; companyName: string | null; createdAt: string
}
export interface AuthResult { accessToken: string; accessTokenExpiresAt: string; user: User }
export interface LoginResponse { requiresTwoFactor: boolean; challengeToken: string | null; auth: AuthResult | null }
export interface Paged<T> { items: T[]; total: number; page: number; pageSize: number }

export interface Company {
  id: string; name: string; shortName: string; taxNumber: string | null; taxOffice: string | null; address: string | null; phone: string | null
  email: string | null; isActive: boolean; linkValidDays: number; autoReminders: boolean; planName: string; planEndsAt: string | null; createdAt: string; userCount: number; processCount: number
}
export interface Employee {
  id: string; firstName: string; lastName: string; fullName: string; nationalIdMasked: string; phone: string; phoneDisplay: string; email: string | null
  position: string | null; department: string | null; startDate: string | null; isArchived: boolean; createdAt: string
  lastProcessStatus: ProcessStatus | null; lastProcessId: string | null
}
export interface TemplateItem {
  id: string; code: string; title: string; category: string | null; method: Method; source: Source; requiresEmployerSignature: boolean; legalNote: string | null
  isActive: boolean; currentVersion: number; pageCount: number; updatedAt: string
}
export interface Template extends Omit<TemplateItem, 'updatedAt'> {
  content: string; contentHash: string; pdfFileName: string | null
  versions: { version: number; contentHash: string; pageCount: number; pdfFileName: string | null; createdAt: string }[]
}
export interface Package {
  id: string; name: string; description: string | null; isDefault: boolean; isActive: boolean; pageCount: number
  items: { templateId: string; code: string; title: string; method: Method; order: number }[]
}
export interface ProcessItem {
  id: string; employeeId: string; employeeName: string; position: string | null; packageName: string; status: ProcessStatus
  documentCount: number; completedCount: number; employeeDoneCount: number; createdAt: string; expiresAt: string; completedAt: string | null
  isExpired: boolean; isLocked: boolean
}
export interface Evidence {
  id: string; signerRole: 'Employee' | 'Employer'; signerName: string; method: Method; createdAt: string; ip: string | null; userAgent: string | null
  contentHash: string; statement: string; scrolledToEnd: boolean; readSeconds: number | null; provider: string | null; providerTransactionId: string | null
  certificateSubject: string | null; certificateSerial: string | null; certificateIssuer: string | null; isSimulated: boolean; isRejection: boolean
}
export interface ProcessDoc {
  id: string; order: number; code: string; title: string; versionNo: number; method: Method; source: Source; requiresEmployerSignature: boolean; status: DocStatus
  pageCount: number; contentHash: string; employeeSignedAt: string | null; employerSignedAt: string | null; wetSignatureNote: string | null; evidences: Evidence[]
  files: FileItem[]; rejectedAt: string | null; rejectReason: string | null
}
export interface Message {
  id: string; channel: 'Sms' | 'Email'; to: string; subject: string | null; body: string; status: 'Sent' | 'Failed' | 'Simulated'; provider: string; error: string | null; createdAt: string
}
export interface ProcessDetail {
  id: string; employee: Employee; packageName: string; status: ProcessStatus; createdAt: string; expiresAt: string; openedAt: string | null
  verifiedAt: string | null; employeeCompletedAt: string | null; completedAt: string | null; cancelledAt: string | null; cancelReason: string | null
  isExpired: boolean; isLocked: boolean; reminderCount: number; hasPdf: boolean; documents: ProcessDoc[]; messages: Message[]; handSignatureFileId: string | null; employerSignatureFileId: string | null
  uploads: EmployeeUpload[] | null
}
export interface CreatedProcess { id: string; link: string; sms: Message | null }
export interface SignRequestStatus { requestId: string; status: SignReqStatus; error: string | null; isSimulation: boolean; message: string }
export interface Dashboard {
  employees: number; activeProcesses: number; awaitingEmployer: number; rejected: number; completedThisMonth: number; pagesSigned: number; expiringSoon: number
  recent: ProcessItem[]; last30Days: { day: string; completed: number; sent: number }[]
}
export interface Audit { id: number; createdAt: string; userName: string | null; action: string; entity: string | null; entityId: string | null; details: string | null; ip: string | null }
export interface Setting { key: string; group: string; label: string; isSecret: boolean; value: string | null; hasValue: boolean; hint: string | null; updatedAt: string | null }
export interface SetupStatus { smsConfigured: boolean; smsProvider: string; mobileSignConfigured: boolean; mobileSignProvider: string; emailConfigured: boolean; simulationAllowed: boolean; smsEnabled: boolean }
export interface Lead {
  id: string; createdAt: string; fullName: string; companyName: string; phone: string; email: string | null; employeeCount: string | null
  message: string | null; source: string | null; status: 'New' | 'Contacted' | 'Won' | 'Lost'; notes: string | null
}

// Personel imza ekranı
export interface SignIntro {
  companyName: string; employeeFirstName: string; phoneMasked: string; documentCount: number; pageCount: number; status: ProcessStatus
  isExpired: boolean; isLocked: boolean; expiresAt: string; byEmail: boolean
}
export interface OtpSent { sentTo: string; expiresInSeconds: number; resendInSeconds: number; devCode: string | null }
export interface SignDoc {
  id: string; order: number; code: string; title: string; method: Method; methodLabel: string; source: Source; requiresEmployerSignature: boolean; pageCount: number
  employeeDone: boolean; status: DocStatus; employeeSignedAt: string | null; content: string | null; contentHash: string; legalNote: string | null; rejectReason: string | null
}
export interface SignOverview {
  companyName: string; employeeName: string; packageName: string; status: ProcessStatus; employeeCompletedAt: string | null
  canComplete: boolean; hasPdf: boolean; documents: SignDoc[]
  form: FormField[]; formDone: boolean; formLocked: boolean; uploads: EmployeeUpload[]
}
export interface EmployeeUpload { key: string; label: string; fileId: string | null; fileName: string | null; contentType: string | null; size: number; uploadedAt: string | null }
export interface FormField { label: string; multiline: boolean; value: string | null; documents: string[]; isDate: boolean }

export interface BulkResult { employeeId: string; employeeName: string; success: boolean; processId: string | null; error: string | null }
export interface ImportResult { total: number; valid: number; created: number; dryRun: boolean; rows: { row: number; name: string; phone: string | null; error: string | null }[] }
export interface Report {
  from: string; to: string; sent: number; completed: number; rejected: number; pending: number; awaitingEmployer: number; avgHoursToComplete: number | null
  pendingList: { processId: string; employeeName: string; position: string | null; phone: string | null; status: ProcessStatus; done: number; total: number
    daysWaiting: number; sentAt: string; expiresAt: string; opened: boolean; reminders: number; rejection: string | null }[]
  documents: { code: string; title: string; sent: number; approved: number; rejected: number; avgReadSeconds: number | null }[]
}
export interface EmployeeFile { fileId: string; processId: string; packageName: string; key: string; label: string; fileName: string; contentType: string; size: number; uploadedAt: string }
