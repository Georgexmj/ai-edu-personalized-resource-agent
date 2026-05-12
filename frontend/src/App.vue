<template>
  <!-- 登录/注册页面 -->
  <div v-if="!isLoggedIn" class="auth-container">
    <div class="auth-header">
      <div class="auth-logo">
        <svg class="logo-svg" viewBox="0 0 64 64" fill="none" xmlns="http://www.w3.org/2000/svg">
          <path d="M32 8L48 20V44L32 56L16 44V20L32 8Z" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
          <path d="M32 16V48M16 28L32 40L48 28" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
        </svg>
        <span class="logo-text">SmartAdapt Lynx</span>
      </div>
      <p class="auth-subtitle">你的AI驱动学习伙伴</p>
    </div>

    <div class="auth-card">
      <div class="auth-welcome">
        <h3 class="welcome-title">欢迎</h3>
        <p class="welcome-desc">登录您的账户或创建新账户</p>
      </div>

      <div class="auth-tabs">
        <button 
          class="tab-btn" 
          :class="{ active: authMode === 'login' }"
          @click="authMode = 'login'"
        >登录</button>
        <button 
          class="tab-btn" 
          :class="{ active: authMode === 'register' }"
          @click="authMode = 'register'"
        >注册</button>
      </div>

      <div class="auth-form">
        <template v-if="authMode === 'login'">
          <div class="form-group">
            <label class="form-label">电子邮箱</label>
            <input 
              v-model="loginForm.username" 
              type="email" 
              class="form-input"
              placeholder="输入您的电子邮箱"
            />
          </div>
          <div class="form-group">
            <label class="form-label">密码</label>
            <input 
              v-model="loginForm.password" 
              type="password" 
              class="form-input"
              placeholder="输入密码"
            />
          </div>
          <button class="auth-btn" @click="login">登录</button>
          <a href="#" class="forgot-password">忘记密码了吗？</a>
        </template>

        <template v-else>
          <div class="form-group">
            <label class="form-label">电子邮箱</label>
            <input 
              v-model="registerForm.email" 
              type="email" 
              class="form-input"
              placeholder="请输入您的电子邮箱"
            />
          </div>
          <div class="form-group">
            <label class="form-label">用户名</label>
            <input 
              v-model="registerForm.username" 
              type="text" 
              class="form-input"
              placeholder="选择一个用户名"
            />
          </div>
          <div class="form-group">
            <label class="form-label">密码</label>
            <input 
              v-model="registerForm.password" 
              type="password" 
              class="form-input"
              placeholder="选择密码"
            />
          </div>
          <button class="auth-btn" @click="register">注册</button>
        </template>
      </div>
    </div>
  </div>

  <!-- 主应用 - 使用路由 -->
  <router-view v-else @logout="handleLogout" @deleteAccount="handleDeleteAccount" />

  <!-- Toast提示 -->
  <transition name="toast">
    <div v-if="toast.show" class="toast" :class="toast.type">
      <span>{{ toast.icon }}</span>
      <span>{{ toast.message }}</span>
    </div>
  </transition>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useRouter } from 'vue-router'

const router = useRouter()

const isLoggedIn = ref(false)
const authMode = ref('login')

const toast = reactive({
  show: false,
  message: '',
  type: 'success',
  icon: ''
})

const loginForm = reactive({
  username: '',
  password: ''
})

const registerForm = reactive({
  username: '',
  email: '',
  password: ''
})

const currentUser = reactive({
  username: '',
  email: ''
})

const loadUsers = () => {
  const saved = localStorage.getItem('registeredUsers')
  if (saved) {
    return JSON.parse(saved)
  }
  return [{
    username: '乔治',
    email: '3455449073@qq.com',
    password: '123456'
  }]
}

const saveUsers = (users) => {
  localStorage.setItem('registeredUsers', JSON.stringify(users))
}

const registeredUsers = reactive(loadUsers())

onMounted(() => {
  const saved = localStorage.getItem('currentUser')
  if (saved) {
    const user = JSON.parse(saved)
    currentUser.username = user.username
    currentUser.email = user.email
    isLoggedIn.value = true
  }
})

function showToast(message, type = 'success', icon = '✅') {
  toast.message = message
  toast.type = type
  toast.icon = icon
  toast.show = true
  setTimeout(() => {
    toast.show = false
  }, 3000)
}

function login() {
  if (!loginForm.username.trim()) {
    showToast('请输入电子邮箱', 'error', '❌')
    return
  }
  if (!loginForm.password.trim()) {
    showToast('请输入密码', 'error', '❌')
    return
  }
  
  const user = registeredUsers.find(u => u.email === loginForm.username && u.password === loginForm.password)
  
  if (user) {
    currentUser.username = user.username
    currentUser.email = user.email
    localStorage.setItem('currentUser', JSON.stringify({
      username: user.username,
      email: user.email
    }))
    isLoggedIn.value = true
    loginForm.username = ''
    loginForm.password = ''
    showToast(`欢迎回来，${user.username}!`, 'success', '👋')
  } else {
    showToast('邮箱或密码错误', 'error', '❌')
  }
}

function register() {
  if (!registerForm.username.trim()) {
    showToast('请输入显示名称', 'error', '❌')
    return
  }
  if (!registerForm.email.trim()) {
    showToast('请输入邮箱', 'error', '❌')
    return
  }
  if (!registerForm.password.trim()) {
    showToast('请输入密码', 'error', '❌')
    return
  }
  
  const existingUser = registeredUsers.find(user => user.email === registerForm.email)
  if (existingUser) {
    showToast('该邮箱已被注册', 'error', '❌')
    return
  }
  
  const username = registerForm.username
  currentUser.username = username
  currentUser.email = registerForm.email
  
  registeredUsers.push({
    username: username,
    email: registerForm.email,
    password: registerForm.password
  })
  
  saveUsers(registeredUsers)
  
  registerForm.username = ''
  registerForm.email = ''
  registerForm.password = ''
  
  authMode.value = 'login'
  showToast(`${username}用户注册成功，正在前往登录页面`, 'success', '✅')
}

function handleLogout() {
  localStorage.removeItem('currentUser')
  isLoggedIn.value = false
  currentUser.username = ''
  currentUser.email = ''
}

function handleDeleteAccount() {
  isLoggedIn.value = false
  router.push('/')
}
</script>

<style>
@import url('https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&display=swap');

* {
  margin: 0;
  padding: 0;
  box-sizing: border-box;
}

body {
  font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  min-height: 100vh;
}

.auth-container {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 20px;
}

.auth-header {
  text-align: center;
  margin-bottom: 32px;
}

.auth-logo {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 12px;
  margin-bottom: 8px;
}

.logo-svg {
  width: 48px;
  height: 48px;
  color: white;
}

.logo-text {
  font-size: 28px;
  font-weight: 700;
  color: white;
}

.auth-subtitle {
  font-size: 16px;
  color: rgba(255, 255, 255, 0.8);
  margin: 0;
}

.auth-card {
  background: white;
  border-radius: 24px;
  padding: 40px;
  width: 100%;
  max-width: 400px;
  box-shadow: 0 20px 60px rgba(0, 0, 0, 0.2);
}

.auth-welcome {
  text-align: center;
  margin-bottom: 24px;
}

.welcome-title {
  font-size: 24px;
  font-weight: 700;
  color: #0f172a;
  margin: 0 0 4px 0;
}

.welcome-desc {
  font-size: 14px;
  color: #64748b;
  margin: 0;
}

.auth-tabs {
  display: flex;
  background: #f8fafc;
  border-radius: 12px;
  padding: 4px;
  margin-bottom: 24px;
}

.tab-btn {
  flex: 1;
  padding: 12px;
  background: none;
  border: none;
  border-radius: 8px;
  font-size: 14px;
  font-weight: 500;
  color: #64748b;
  cursor: pointer;
  transition: all 0.2s ease;
}

.tab-btn.active {
  background: white;
  color: #0f172a;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.08);
}

.auth-form {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.form-label {
  font-size: 13px;
  font-weight: 500;
  color: #334155;
}

.form-input {
  padding: 14px 16px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  font-size: 14px;
  transition: all 0.2s ease;
}

.form-input:focus {
  outline: none;
  border-color: #8b5cf6;
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.1);
}

.auth-btn {
  margin-top: 8px;
  padding: 14px;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  border: none;
  border-radius: 12px;
  font-size: 15px;
  font-weight: 600;
  color: white;
  cursor: pointer;
  transition: all 0.2s ease;
}

.auth-btn:hover {
  transform: translateY(-1px);
  box-shadow: 0 8px 24px rgba(102, 126, 234, 0.4);
}

.forgot-password {
  text-align: center;
  font-size: 13px;
  color: #8b5cf6;
  text-decoration: none;
}

.forgot-password:hover {
  text-decoration: underline;
}

.toast {
  position: fixed;
  top: 24px;
  left: 50%;
  transform: translateX(-50%);
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 16px 24px;
  border-radius: 12px;
  font-size: 15px;
  font-weight: 500;
  z-index: 2000;
  box-shadow: 0 10px 40px rgba(0, 0, 0, 0.15);
}

.toast.success {
  background: #dcfce7;
  color: #166534;
}

.toast.error {
  background: #fef2f2;
  color: #991b1b;
}

.toast-enter-active, .toast-leave-active {
  transition: all 0.3s ease;
}

.toast-enter-from, .toast-leave-to {
  opacity: 0;
  transform: translateX(-50%) translateY(-20px);
}
</style>
