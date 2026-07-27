import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { login as apiLogin, logout as apiLogout } from '@/api'
import { STORAGE_KEYS } from '@/utils/constants'

export const useAuthStore = defineStore('auth', () => {
  const token = ref(localStorage.getItem(STORAGE_KEYS.TOKEN) || '')
  const studentId = ref(localStorage.getItem(STORAGE_KEYS.STUDENT_ID) || '')
  const studentName = ref(localStorage.getItem(STORAGE_KEYS.STUDENT_NAME) || '')
  const loading = ref(false)
  const error = ref('')

  const isLoggedIn = computed(() => !!token.value)

  async function loginAction(id: string) {
    loading.value = true
    error.value = ''
    try {
      const res = await apiLogin(id)
      token.value = res.token
      studentId.value = res.studentId
      studentName.value = res.studentName
      localStorage.setItem(STORAGE_KEYS.TOKEN, res.token)
      localStorage.setItem(STORAGE_KEYS.STUDENT_ID, res.studentId)
      localStorage.setItem(STORAGE_KEYS.STUDENT_NAME, res.studentName)
      return true
    } catch (e: any) {
      error.value = e.message || '登录失败'
      return false
    } finally {
      loading.value = false
    }
  }

  async function logoutAction() {
    try { await apiLogout() } catch { /* ignore */ }
    token.value = ''
    studentId.value = ''
    studentName.value = ''
    localStorage.clear()
  }

  return { token, studentId, studentName, loading, error, isLoggedIn, loginAction, logoutAction }
})
