export const API_BASE = '/api'

// SSE 需要直连后端（https://localhost:3000），因为 vite proxy 会缓冲 SSE 流导致 fetch 挂起
export const BACKEND_BASE = 'https://localhost:3000'

export const STORAGE_KEYS = {
  TOKEN: 'a3_token',
  STUDENT_ID: 'a3_student_id',
  STUDENT_NAME: 'a3_student_name',
  CHAT_SESSION_ID: 'a3_chat_session_id',
} as const
