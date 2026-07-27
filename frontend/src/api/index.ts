import { STORAGE_KEYS, API_BASE } from '@/utils/constants'

function getToken(): string {
  return localStorage.getItem(STORAGE_KEYS.TOKEN) || ''
}

function authHeaders(): Record<string, string> {
  return {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${getToken()}`,
  }
}

async function handleResponse(res: Response) {
  if (res.status === 401) {
    localStorage.clear()
    window.location.href = '/login'
    throw new Error('登录已过期，请重新登录')
  }
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }))
    throw new Error(err.error || `请求失败: ${res.status}`)
  }
  return res.json()
}

// ===== 认证 =====

export interface LoginResponse {
  token: string
  studentId: string
  studentName: string
  expiresIn: number
}

export async function login(studentId: string): Promise<LoginResponse> {
  const res = await fetch(`${API_BASE}/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ studentId }),
  })
  return handleResponse(res)
}

export async function logout(): Promise<void> {
  await fetch(`${API_BASE}/auth/logout`, {
    method: 'POST',
    headers: authHeaders(),
  })
  localStorage.clear()
}

// ===== 聊天 =====

export interface HistorySession {
  fileName: string
  summary: string
  dateTime: string
}

export interface HistoryResponse {
  studentId: string
  total: number
  sessions: HistorySession[]
}

export async function getHistory(): Promise<HistoryResponse> {
  const res = await fetch(`${API_BASE}/chat/history`, {
    headers: authHeaders(),
  })
  return handleResponse(res)
}

export interface ChatStartResponse {
  chatSessionId: string
  message: string
}

export async function startChat(historyFileName?: string): Promise<ChatStartResponse> {
  const res = await fetch(`${API_BASE}/chat/start`, {
    method: 'POST',
    headers: authHeaders(),
    body: JSON.stringify({ historyFileName: historyFileName || null }),
  })
  return handleResponse(res)
}

export interface ChatMessageResponse {
  chatSessionId: string
  response: string
  files?: string[]
}

export async function sendMessage(chatSessionId: string, message: string): Promise<ChatMessageResponse> {
  const res = await fetch(`${API_BASE}/chat/message`, {
    method: 'POST',
    headers: authHeaders(),
    body: JSON.stringify({ chatSessionId, message }),
  })
  return handleResponse(res)
}

export async function endChat(chatSessionId: string): Promise<void> {
  await fetch(`${API_BASE}/chat/end`, {
    method: 'POST',
    headers: authHeaders(),
    body: JSON.stringify({ chatSessionId }),
  })
}

// ===== 文件 =====

export interface ExamUploadResponse {
  message: string
  fileName: string
  filePath: string
  downloadUrl: string
  hint: string
}

export async function uploadExamFile(file: File): Promise<ExamUploadResponse> {
  const formData = new FormData()
  formData.append('file', file)

  const res = await fetch(`${API_BASE}/exam/upload`, {
    method: 'POST',
    headers: {
      'Authorization': `Bearer ${getToken()}`,
    },
    body: formData,
  })
  return handleResponse(res)
}

export function getDownloadUrl(filePath: string): string {
  return `${API_BASE}/files/download?path=${encodeURIComponent(filePath)}&token=${encodeURIComponent(getToken())}`
}

/** 带认证令牌获取文件内容（用于预览），返回 Blob */
export async function fetchFileWithAuth(filePath: string): Promise<Blob> {
  const res = await fetch(`${API_BASE}/files/download?path=${encodeURIComponent(filePath)}`, {
    headers: { 'Authorization': `Bearer ${getToken()}` },
  })
  if (!res.ok) throw new Error(`获取文件失败: ${res.status}`)
  return res.blob()
}

/** 触发带认证的文件下载 */
export async function downloadFileWithAuth(filePath: string, fileName?: string) {
  const blob = await fetchFileWithAuth(filePath)
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = fileName || filePath.split(/[\\/]/).pop() || 'download'
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  URL.revokeObjectURL(url)
}

// ===== 学生画像 =====

export interface ImageStartResponse {
  imageSessionId: string
  question: string
  questionIndex: number
  totalQuestions: number
}

export async function imageStart(name?: string): Promise<ImageStartResponse> {
  const res = await fetch(`${API_BASE}/image/start`, {
    method: 'POST',
    headers: authHeaders(),
    body: JSON.stringify({ name: name || null }),
  })
  return handleResponse(res)
}

export interface ImageAnswerResponse {
  done: boolean
  imageSessionId: string
  question?: string
  questionIndex?: number
  totalQuestions?: number
  result?: string
}

export async function imageAnswer(
  imageSessionId: string,
  answer: string
): Promise<ImageAnswerResponse> {
  const res = await fetch(`${API_BASE}/image/answer`, {
    method: 'POST',
    headers: authHeaders(),
    body: JSON.stringify({ imageSessionId, answer }),
  })
  return handleResponse(res)
}

// 画像保存与加载
export interface ImageSaveData {
  studentName: string
  totalQuestions: number
  questions: { question: string; options: string[] }[]
  answers: string[]
  result: string
}

export async function imageSave(data: ImageSaveData): Promise<{ message: string; path: string }> {
  const res = await fetch(`${API_BASE}/image/save`, {
    method: 'POST',
    headers: authHeaders(),
    body: JSON.stringify(data),
  })
  return handleResponse(res)
}

// ===== 分屏预览：轮询待处理文件 =====

export interface PendingFilesResponse {
  files: string[]
}

export async function getPendingFiles(chatSessionId: string): Promise<PendingFilesResponse> {
  const res = await fetch(
    `${API_BASE}/chat/pending-files?chatSessionId=${encodeURIComponent(chatSessionId)}`,
    { headers: authHeaders() },
  )
  return handleResponse(res)
}

export async function imageLoad(): Promise<any> {
  const res = await fetch(`${API_BASE}/image/load`, {
    headers: authHeaders(),
  })
  return handleResponse(res)
}

// ===== 运行时配置（API Key 网页端输入） =====

export interface ConfigStatus {
  configured: boolean
  modelName: string
}

export async function getConfigStatus(): Promise<ConfigStatus> {
  const res = await fetch(`${API_BASE}/config/status`, {
    headers: { 'Authorization': `Bearer ${getToken()}` },
  })
  return handleResponse(res)
}

export interface ConfigSetResponse {
  message: string
  modelName: string
}

export async function setConfig(apiKey: string, endpoint?: string): Promise<ConfigSetResponse> {
  const res = await fetch(`${API_BASE}/config/set`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ apiKey, endpoint: endpoint || null }),
  })
  return handleResponse(res)
}
