<script setup lang="ts">
import { useChatStore } from '@/stores/chat'
import { useAuthStore } from '@/stores/auth'
import { useRouter } from 'vue-router'
import {
  Plus, MessageSquare, LogOut, PanelLeftClose, Loader2, User,
} from 'lucide-vue-next'
import { ref } from 'vue'

defineEmits<{ close: [] }>()
const chat = useChatStore()
const auth = useAuthStore()
const router = useRouter()
const creating = ref(false)

async function handleNewChat() {
  creating.value = true
  await chat.newSession()
  creating.value = false
}

async function handleSelectHistory(fileName: string) {
  await chat.newSession(fileName)
}

async function handleLogout() {
  await auth.logoutAction()
  chat.clear()
  router.push('/login')
}
</script>

<template>
  <aside class="w-72 h-screen bg-slate-900 border-r border-slate-800 flex flex-col flex-shrink-0 overflow-hidden">
    <!-- 侧边栏头部 -->
    <div class="flex items-center justify-between p-4 border-b border-slate-800">
      <button
        @click="handleNewChat"
        :disabled="creating"
        class="flex-1 flex items-center justify-center gap-2 px-3 py-2.5
               bg-amber-500 hover:bg-amber-400 text-white text-sm font-medium rounded-xl
               transition-all duration-200 disabled:opacity-50"
      >
        <Loader2 v-if="creating" class="w-4 h-4 animate-spin" />
        <Plus v-else class="w-4 h-4" />
        新建对话
      </button>
      <button
        @click="$emit('close')"
        class="ml-2 p-2 rounded-lg text-slate-400 hover:text-slate-200 hover:bg-slate-800 transition-colors"
      >
        <PanelLeftClose class="w-4 h-4" />
      </button>
    </div>

    <!-- 历史会话列表 -->
    <div class="flex-1 overflow-y-auto p-2 space-y-1">
      <!-- 学生画像入口 -->
      <button
        @click="router.push('/profile')"
        class="w-full flex items-center gap-2 px-3 py-2.5 rounded-lg text-left text-sm
               text-violet-400 hover:bg-violet-500/10 transition-colors mb-2"
      >
        <User class="w-4 h-4" />
        学生画像
      </button>

      <p class="px-3 py-2 text-xs font-medium text-slate-500 uppercase tracking-wider">历史会话</p>

      <div v-if="chat.sessions.length === 0" class="px-3 py-8 text-center">
        <MessageSquare class="w-8 h-8 text-slate-700 mx-auto mb-2" />
        <p class="text-xs text-slate-600">暂无历史会话</p>
      </div>

      <button
        v-for="session in chat.sessions"
        :key="session.fileName"
        @click="handleSelectHistory(session.fileName)"
        class="w-full text-left px-3 py-2.5 rounded-lg
               transition-all duration-150 group
               hover:bg-slate-800/80"
        :class="{
          'bg-slate-800 border-l-2 border-amber-500': session.fileName === chat.currentHistoryFile,
          'border-l-2 border-transparent': session.fileName !== chat.currentHistoryFile,
        }"
      >
        <p class="text-sm text-slate-300 truncate group-hover:text-slate-100">
          {{ session.summary }}
        </p>
        <p class="text-xs text-slate-600 mt-0.5">{{ session.dateTime }}</p>
      </button>
    </div>

    <!-- 底部用户信息 -->
    <div class="p-4 border-t border-slate-800">
      <div class="flex items-center justify-between">
        <div class="min-w-0">
          <p class="text-sm text-slate-300 truncate">{{ auth.studentName || '未登录' }}</p>
          <p class="text-xs text-slate-600 truncate">{{ auth.studentId }}</p>
        </div>
        <button
          @click="handleLogout"
          class="p-2 rounded-lg text-slate-500 hover:text-red-400 hover:bg-slate-800 transition-colors"
          title="退出登录"
        >
          <LogOut class="w-4 h-4" />
        </button>
      </div>
    </div>
  </aside>
</template>
