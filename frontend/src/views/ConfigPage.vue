<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { setConfig } from '@/api'
import { Key, CheckCircle, AlertCircle } from 'lucide-vue-next'

const router = useRouter()
const apiKey = ref('')
const endpoint = ref('https://api.deepseek.com/v1')
const loading = ref(false)
const error = ref('')
const success = ref('')

async function handleSubmit() {
  if (!apiKey.value.trim()) {
    error.value = '请输入 API Key'
    return
  }
  loading.value = true
  error.value = ''
  success.value = ''

  try {
    const res = await setConfig(apiKey.value.trim(), endpoint.value.trim() || undefined)
    success.value = res.message
    setTimeout(() => router.push('/'), 1500)
  } catch (e: any) {
    error.value = e.message
  } finally {
    loading.value = false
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
          <Key class="w-8 h-8 text-white" />
        </div>
        <h1 class="text-3xl font-bold tracking-tight">
          <span class="text-white">配置</span>
          <span class="text-amber-400"> API Key</span>
        </h1>
        <p class="text-slate-400 mt-2 text-sm">输入你的 DeepSeek API Key，验证通过后即可使用全部功能</p>
      </div>

      <!-- 表单 -->
      <div class="bg-slate-900/80 backdrop-blur-sm border border-slate-800 rounded-2xl p-8 shadow-2xl">
        <form @submit.prevent="handleSubmit" class="space-y-5">
          <div>
            <label class="block text-sm font-medium text-slate-300 mb-2">API Key</label>
            <input
              v-model="apiKey"
              type="password"
              placeholder="sk-..."
              class="w-full px-4 py-3 bg-slate-800 border border-slate-700 rounded-xl
                     text-slate-100 placeholder-slate-500 font-mono text-sm
                     focus:outline-none focus:border-amber-500/70 focus:ring-2 focus:ring-amber-500/20
                     transition-all duration-200"
              :disabled="loading"
            />
          </div>

          <div>
            <label class="block text-sm font-medium text-slate-300 mb-2">API Endpoint（可选）</label>
            <input
              v-model="endpoint"
              type="text"
              placeholder="https://api.deepseek.com/v1"
              class="w-full px-4 py-3 bg-slate-800 border border-slate-700 rounded-xl
                     text-slate-100 placeholder-slate-500 font-mono text-sm
                     focus:outline-none focus:border-amber-500/70 focus:ring-2 focus:ring-amber-500/20
                     transition-all duration-200"
              :disabled="loading"
            />
          </div>

          <!-- Success -->
          <div v-if="success" class="flex items-center gap-2 text-emerald-400 text-sm bg-emerald-500/10 border border-emerald-500/20 rounded-lg px-3 py-2">
            <CheckCircle class="w-4 h-4 flex-shrink-0" />
            {{ success }}
          </div>

          <!-- Error -->
          <div v-if="error" class="flex items-center gap-2 text-red-400 text-sm bg-red-500/10 border border-red-500/20 rounded-lg px-3 py-2">
            <AlertCircle class="w-4 h-4 flex-shrink-0" />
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
            <span v-if="loading" class="inline-block w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />
            {{ loading ? '验证中...' : '验证并保存' }}
          </button>
        </form>

        <div class="mt-6 pt-5 border-t border-slate-800">
          <p class="text-xs text-slate-500 text-center">
            所有 Agent 将统一使用
            <code class="text-amber-400/70 bg-amber-400/10 px-1 rounded">deepseek-v4-pro</code>
            模型
          </p>
        </div>
      </div>
    </div>
  </div>
</template>
