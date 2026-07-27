import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import {
  getHistory, startChat, sendMessage, endChat, uploadExamFile, getDownloadUrl,
  fetchFileWithAuth, downloadFileWithAuth,
  type HistorySession,
} from '@/api'
import { STORAGE_KEYS, API_BASE, BACKEND_BASE } from '@/utils/constants'

export interface Message {
  id: string
  role: 'user' | 'assistant'
  content: string
  timestamp: number
  files?: string[]  // [FILE] 路径列表用于分屏预览
}

export const useChatStore = defineStore('chat', () => {
  const messages = ref<Message[]>([])
  const chatSessionId = ref(localStorage.getItem(STORAGE_KEYS.CHAT_SESSION_ID) || '')
  const sessions = ref<HistorySession[]>([])
  const currentHistoryFile = ref('')
  const sending = ref(false)
  const uploading = ref(false)

  // ===== 分屏预览：SSE 推送的文件 =====
  const pendingPreviewFiles = ref<string[]>([])
  let sseAbortController: AbortController | null = null
  let sseRunning = false
  let pollingTimer: ReturnType<typeof setInterval> | null = null

  const hasSession = computed(() => !!chatSessionId.value)

  // ===== 初始化 =====
  async function loadHistory() {
    try {
      const res = await getHistory()
      sessions.value = res.sessions
    } catch {
      sessions.value = []
    }
  }

  async function newSession(historyFileName?: string) {
    // 先结束旧会话（异步，不阻塞新会话创建）
    if (chatSessionId.value && !historyFileName) {
      const oldId = chatSessionId.value
      endChat(oldId).catch(() => {})  // fire-and-forget，新会话立即可用
    }
    // 立即清空旧会话 ID 并创建新会话
    chatSessionId.value = ''
    messages.value = []
    pendingPreviewFiles.value = [] // 新会话不显示旧文件

    const res = await startChat(historyFileName)
    chatSessionId.value = res.chatSessionId
    currentHistoryFile.value = historyFileName || ''
    localStorage.setItem(STORAGE_KEYS.CHAT_SESSION_ID, res.chatSessionId)
    if (res.message && !historyFileName) {
      addMessage('assistant', res.message)
    }
    await loadHistory()
  }

  // ===== 消息 =====
  function addMessage(role: 'user' | 'assistant', content: string, id?: string, files?: string[]) {
    messages.value.push({
      id: id || `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`,
      role,
      content,
      timestamp: Date.now(),
      files,
    })
  }

  /** 通过 SSE 流式接收 AI 回复并实时更新，文件生成由轮询获取 */
  async function streamResponse(placeholderId: string, message: string) {
    const token = localStorage.getItem(STORAGE_KEYS.TOKEN) || ''
    // 走 Vite 代理 /api 避免自签证书问题
    const url = `/api/chat/message-stream`
    const response = await fetch(url, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`,
      },
      body: JSON.stringify({ chatSessionId: chatSessionId.value, message }),
    })

    if (!response.ok) throw new Error(`HTTP ${response.status}`)

    const reader = response.body!.getReader()
    const decoder = new TextDecoder()
    let buffer = ''
    let fullText = ''

    while (true) {
      const { done, value } = await reader.read()
      if (done) break

      buffer += decoder.decode(value, { stream: true })
      const lines = buffer.split('\n')
      buffer = lines.pop() || ''

      for (const line of lines) {
        if (line.startsWith('data: ')) {
          let sessionError: string | null = null
          try {
            const data = JSON.parse(line.slice(6))
            if (data.token) {
              fullText += data.token
              const idx = messages.value.findIndex(m => m.id === placeholderId)
              if (idx >= 0) messages.value[idx].content = fullText
            } else if (data.done) {
              const idx = messages.value.findIndex(m => m.id === placeholderId)
              if (idx >= 0) {
                messages.value[idx].content = fullText
                messages.value[idx].id = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
              }
            } else if (data.error) {
              const idx = messages.value.findIndex(m => m.id === placeholderId)
              if (idx >= 0) {
                messages.value[idx].content = `错误: ${data.error}`
                messages.value[idx].id = `${Date.now()}-error`
              }
              sessionError = data.error
            }
          } catch { /* 跳过解析错误 */ }
          if (sessionError) throw new Error(sessionError)
        }
      }
    }
  }

  async function send(input: string) {
    if (sending.value || !input.trim()) return

    // 会话可能因后端重启而丢失，自动重建
    if (!chatSessionId.value) {
      await newSession()
    }

    addMessage('user', input.trim())
    sending.value = true

    const placeholderId = `${Date.now()}-loading`
    addMessage('assistant', '', placeholderId)

    await _doStreamSend(input.trim(), placeholderId)
    sending.value = false
  }

  /** 内部发送逻辑，重试时不重复添加用户消息 */
  async function _doStreamSend(message: string, placeholderId: string) {
    try {
      await streamResponse(placeholderId, message)
    } catch (e: any) {
      if (e.message?.includes('会话不存在')) {
        // 移除失败的占位，重建会话，重试（不重复添加用户消息）
        const idx = messages.value.findIndex(m => m.id === placeholderId)
        if (idx >= 0) messages.value.splice(idx, 1)
        await newSession()
        const newPlaceholderId = `${Date.now()}-loading`
        addMessage('assistant', '', newPlaceholderId)
        await _doStreamSend(message, newPlaceholderId)
        return
      }
      const idx = messages.value.findIndex(m => m.id === placeholderId)
      if (idx >= 0) {
        messages.value[idx].content = `请求失败: ${e.message}`
        messages.value[idx].id = `${Date.now()}-error`
      }
    }
  }

  /** 上传暂存文件 + 发送消息：先上传文件，再将文件路径附在消息中一起发送 */
  async function sendWithFiles(text: string, files: File[]) {
    if (!chatSessionId.value || sending.value) return

    sending.value = true
    let fullMessage = text || ''

    // 先上传所有暂存的文件
    const uploadResults: string[] = []
    for (const file of files) {
      try {
        const res = await uploadExamFile(file)
        uploadResults.push(res.filePath)
      } catch (e: any) {
        addMessage('assistant', `文件 ${file.name} 上传失败: ${e.message}`)
      }
    }

    // 将文件路径附到用户消息中
    if (uploadResults.length > 0) {
      const fileList = uploadResults.map(p => `[FILE]${p}[/FILE]`).join('\n')
      fullMessage = fullMessage
        ? `${fullMessage}\n\n${fileList}`
        : `已上传文件: ${fileList}`
    }

    if (!fullMessage.trim()) {
      sending.value = false
      return
    }

    addMessage('user', fullMessage.trim())

    const placeholderId = `${Date.now()}-loading`
    addMessage('assistant', '', placeholderId)

    try {
      await streamResponse(placeholderId, fullMessage.trim())
    } catch (e: any) {
      const idx = messages.value.findIndex(m => m.id === placeholderId)
      if (idx >= 0) {
        messages.value[idx].content = `请求失败: ${e.message}`
        messages.value[idx].id = `${Date.now()}-error`
      }
    } finally {
      sending.value = false
    }
  }

  // ===== 轮询分屏预览文件 =====
  async function uploadFile(file: File): Promise<{ fileName: string; filePath: string; downloadUrl: string } | null> {
    uploading.value = true
    try {
      const res = await uploadExamFile(file)
      addMessage('assistant', `文件 **${res.fileName}** 已上传成功！\n\n${res.hint}`)
      return { fileName: res.fileName, filePath: res.filePath, downloadUrl: res.downloadUrl }
    } catch (e: any) {
      addMessage('assistant', `文件上传失败: ${e.message}`)
      return null
    } finally {
      uploading.value = false
    }
  }

  // ===== 文件下载 (带认证) =====
  function downloadFile(filePath: string) {
    downloadFileWithAuth(filePath).catch(e => {
      console.error('下载失败:', e)
    })
  }

  // ===== 文件预览 URL 获取 =====
  async function getPreviewUrl(filePath: string): Promise<string | null> {
    try {
      const blob = await fetchFileWithAuth(filePath)
      return URL.createObjectURL(blob)
    } catch {
      return null
    }
  }

  // ===== SSE 连接（fetch + ReadableStream，兼容自签证书） =====
  async function startSSEConnection(token: string) {
    stopSSEConnection()
    startPolling(token)  // 轮询兜底，与 SSE 同时运行
    if (!chatSessionId.value) {
      console.warn('[SSE] chatSessionId 为空，延迟重试...')
      sseRunning = true
      // 每 500ms 重试直到 chatSessionId 可用
      const waitForSession = setInterval(() => {
        if (!sseRunning) { clearInterval(waitForSession); return }
        if (chatSessionId.value) {
          clearInterval(waitForSession)
          startSSEConnection(token)
        }
      }, 500)
      return
    }

    console.log('[SSE] 正在连接, chatSessionId:', chatSessionId.value)
    sseRunning = true
    sseAbortController = new AbortController()
    // 直连后端 HTTPS，避免 vite proxy 缓冲 SSE 流
    const url = `${BACKEND_BASE}/api/chat/file-stream?chatSessionId=${encodeURIComponent(chatSessionId.value)}&token=${encodeURIComponent(token)}`

    // 递归重连
    const connect = async () => {
      if (!sseRunning) return
      try {
        const response = await fetch(url, {
          headers: { 'Accept': 'text/event-stream' },
          signal: sseAbortController!.signal,
        })

        if (!response.ok) {
          console.error(`[SSE] 连接失败: HTTP ${response.status}`)
          if (sseRunning) setTimeout(connect, 3000)
          return
        }

        const reader = response.body!.getReader()
        const decoder = new TextDecoder()
        let buffer = ''

        while (sseRunning) {
          const { done, value } = await reader.read()
          if (done) break

          buffer += decoder.decode(value, { stream: true })
          const lines = buffer.split('\n')
          buffer = lines.pop() || ''

          for (const line of lines) {
            if (line.startsWith('data: ')) {
              try {
                const data = JSON.parse(line.slice(6))
                if (data.file) {
                  const existing = new Set(pendingPreviewFiles.value)
                  if (!existing.has(data.file)) {
                    pendingPreviewFiles.value.push(data.file)
                  }
                }
              } catch { /* 跳过解析错误 */ }
            }
          }
        }
      } catch (e: any) {
        if (e.name === 'AbortError') return
        console.error('[SSE] 流错误:', e.message)
      }

      // 断线自动重连
      if (sseRunning) setTimeout(connect, 3000)
    }

    connect()
  }

  function stopSSEConnection() {
    sseRunning = false
    if (sseAbortController) {
      sseAbortController.abort()
      sseAbortController = null
    }
    stopPolling()
  }

  // ===== 轮询兜底：每 3 秒检查一次待推送文件（SSE 不可靠时的保底方案） =====
  function startPolling(authToken: string) {
    if (pollingTimer) clearInterval(pollingTimer)
    pollingTimer = setInterval(async () => {
      if (!chatSessionId.value) return
      try {
        const res = await fetch(`${API_BASE}/chat/pending-files?chatSessionId=${encodeURIComponent(chatSessionId.value)}`, {
          headers: { 'Authorization': `Bearer ${authToken}` },
        })
        if (res.ok) {
          const data = await res.json()
          if (data.files && Array.isArray(data.files)) {
            for (const f of data.files) {
              if (!pendingPreviewFiles.value.includes(f)) {
                pendingPreviewFiles.value.push(f)
              }
            }
          }
        }
      } catch { /* 静默失败 */ }
    }, 3000)
  }

  function stopPolling() {
    if (pollingTimer) {
      clearInterval(pollingTimer)
      pollingTimer = null
    }
  }

  /** 从分屏预览中移除指定文件 */
  function dismissPreviewFile(filePath: string) {
    const idx = pendingPreviewFiles.value.indexOf(filePath)
    if (idx >= 0) pendingPreviewFiles.value.splice(idx, 1)
  }

  // ===== 会话结束 =====
  async function endSession() {
    if (chatSessionId.value) {
      try { await endChat(chatSessionId.value) } catch { /* ignore */ }
    }
    chatSessionId.value = ''
    messages.value = []
    localStorage.removeItem(STORAGE_KEYS.CHAT_SESSION_ID)
    await loadHistory()
  }

  // ===== 浏览器关闭时自动结束会话 =====
  let pagehideRegistered = false
  function setupAutoEndOnLeave(authToken: string) {
    if (pagehideRegistered) return
    pagehideRegistered = true
    window.addEventListener('pagehide', () => {
      if (chatSessionId.value) {
        fetch(`${API_BASE}/chat/end`, {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${authToken}`,
          },
          body: JSON.stringify({ chatSessionId: chatSessionId.value }),
          keepalive: true,
        })
      }
    })
  }

  // ===== 清理 =====
  function clear() {
    chatSessionId.value = ''
    messages.value = []
    sessions.value = []
    currentHistoryFile.value = ''
    localStorage.removeItem(STORAGE_KEYS.CHAT_SESSION_ID)
  }

  return {
    messages, chatSessionId, sessions, currentHistoryFile, sending, uploading,
    pendingPreviewFiles,
    hasSession,
    loadHistory, newSession, send, sendWithFiles, uploadFile, downloadFile, getPreviewUrl, endSession, clear,
    addMessage, setupAutoEndOnLeave,
    startSSEConnection, stopSSEConnection, dismissPreviewFile,
  }
})
