<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { LogIn, BookOpen } from 'lucide-vue-next'

const router = useRouter()
const auth = useAuthStore()
const studentId = ref('')
const loading = ref(false)
const error = ref('')

async function handleLogin() {
  if (!studentId.value.trim()) {
    error.value = '请输入学号'
    return
  }
  loading.value = true
  error.value = ''
  const ok = await auth.loginAction(studentId.value.trim())
  loading.value = false
  if (ok) {
    router.push('/')
  }
}
</script>

<template>
  <div class="min-h-screen flex items-center justify-center bg-slate-950 p-4">
    <!-- 背景装饰 -->
    <div class="absolute inset-0 overflow-hidden pointer-events-none">
      <div class="absolute top-1/4 left-1/4 w-96 h-96 bg-amber-500/5 rounded-full blur-3xl" />
      <div class="absolute bottom-1/4 right-1/4 w-64 h-64 bg-blue-500/5 rounded-full blur-3xl" />
    </div>

    <div class="relative w-full max-w-md animate-fade-in">
      <!-- Logo & 标题 -->
      <div class="text-center mb-8">
        <div class="inline-flex items-center justify-center w-16 h-16 rounded-2xl bg-gradient-to-br from-amber-500 to-amber-600 shadow-lg shadow-amber-500/20 mb-4">
          <BookOpen class="w-8 h-8 text-white" />
        </div>
        <h1 class="text-3xl font-bold tracking-tight">
          <span class="text-white">A3</span>
          <span class="text-amber-400"> 学习助手</span>
        </h1>
        <p class="text-slate-400 mt-2 text-sm">多 Agent 智能学习平台</p>
      </div>

      <!-- 登录表单 -->
      <div class="bg-slate-900/80 backdrop-blur-sm border border-slate-800 rounded-2xl p-8 shadow-2xl">
        <form @submit.prevent="handleLogin" class="space-y-5">
          <div>
            <label for="studentId" class="block text-sm font-medium text-slate-300 mb-2">学号</label>
            <input
              id="studentId"
              v-model="studentId"
              type="text"
              placeholder="请输入你的学号"
              class="w-full px-4 py-3 bg-slate-800 border border-slate-700 rounded-xl
                     text-slate-100 placeholder-slate-500
                     focus:outline-none focus:border-amber-500/70 focus:ring-2 focus:ring-amber-500/20
                     transition-all duration-200"
              :disabled="loading"
            />
          </div>

          <div v-if="error" class="text-red-400 text-sm bg-red-500/10 border border-red-500/20 rounded-lg px-3 py-2">
            {{ error }}
          </div>

          <button
            type="submit"
            :disabled="loading"
            class="w-full flex items-center justify-center gap-2 px-4 py-3
                   bg-gradient-to-r from-amber-500 to-amber-600 hover:from-amber-400 hover:to-amber-500
                   text-white font-medium rounded-xl
                   shadow-lg shadow-amber-500/20 hover:shadow-amber-500/30
                   transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed"
          >
            <LogIn v-if="!loading" class="w-4 h-4" />
            <span v-if="loading" class="inline-block w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />
            {{ loading ? '登录中...' : '登录' }}
          </button>
        </form>

        <!-- 功能预览 -->
        <div class="mt-6 pt-5 border-t border-slate-800">
          <p class="text-xs text-slate-500 text-center mb-3">登录后可体验</p>
          <div class="grid grid-cols-3 gap-2 text-center">
            <div class="text-xs text-slate-500">
              <div class="text-amber-400 mb-1">&#9670;</div> 出题批改
            </div>
            <div class="text-xs text-slate-500">
              <div class="text-amber-400 mb-1">&#9670;</div> 动画演示
            </div>
            <div class="text-xs text-slate-500">
              <div class="text-amber-400 mb-1">&#9670;</div> 知识库
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
