<script setup lang="ts">
import { onMounted, onUnmounted, nextTick, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useChatStore } from '@/stores/chat'
import { useAuthStore } from '@/stores/auth'
import Sidebar from '@/components/Sidebar.vue'
import ChatMessage from '@/components/ChatMessage.vue'
import ChatInput from '@/components/ChatInput.vue'
import SplitPreview from '@/components/SplitPreview.vue'
import { BookOpen, PanelLeftClose, PanelLeft, User } from 'lucide-vue-next'

const router = useRouter()
const chat = useChatStore()
const auth = useAuthStore()
const messagesContainer = ref<HTMLElement | null>(null)
const sidebarOpen = ref(true)

onMounted(async () => {
  // 浏览器关闭/标签页关闭时自动结束会话
  chat.setupAutoEndOnLeave(auth.token)
  // 如果已有 session，恢复；否则创建新 session
  if (chat.chatSessionId) {
    await chat.loadHistory()
  } else {
    await chat.newSession()
  }
  // 启动 SSE 连接接收服务端推送文件
  chat.startSSEConnection(auth.token)
})

onUnmounted(() => {
  chat.stopSSEConnection()
})

// 自动滚动到底部
watch(
  () => chat.messages.length,
  async () => {
    await nextTick()
    scrollToBottom()
  },
)

function scrollToBottom() {
  if (messagesContainer.value) {
    messagesContainer.value.scrollTop = messagesContainer.value.scrollHeight
  }
}

function toggleSidebar() {
  sidebarOpen.value = !sidebarOpen.value
}

async function handleSend(text: string, files: File[]) {
  if (files.length > 0) {
    await chat.sendWithFiles(text, files)
  } else {
    chat.send(text)
  }
}
</script>

<template>
  <div class="h-screen flex bg-slate-950 overflow-hidden">
    <!-- 侧边栏 -->
    <Transition name="sidebar">
      <Sidebar
        v-if="sidebarOpen"
        @close="toggleSidebar"
      />
    </Transition>

    <!-- 主内容区 -->
    <div class="flex-1 flex flex-col min-w-0">
      <!-- 顶栏 -->
      <header class="flex items-center justify-between h-14 px-4 bg-slate-900/80 backdrop-blur-sm border-b border-slate-800 flex-shrink-0">
        <div class="flex items-center gap-3">
          <button
            @click="toggleSidebar"
            class="p-2 rounded-lg text-slate-400 hover:text-slate-200 hover:bg-slate-800 transition-colors"
            :title="sidebarOpen ? '收起侧边栏' : '展开侧边栏'"
          >
            <PanelLeftClose v-if="sidebarOpen" class="w-5 h-5" />
            <PanelLeft v-else class="w-5 h-5" />
          </button>
          <div class="flex items-center gap-2">
            <div class="w-7 h-7 rounded-lg bg-amber-500 flex items-center justify-center">
              <BookOpen class="w-4 h-4 text-white" />
            </div>
            <h1 class="text-sm font-semibold text-slate-200">A3 学习助手</h1>
          </div>
        </div>
        <div class="flex items-center gap-2 text-xs text-slate-500">
          <span>{{ auth.studentName || auth.studentId }}</span>
        </div>
      </header>

      <!-- 消息区域 -->
      <div
        ref="messagesContainer"
        class="flex-1 overflow-y-auto px-4 py-6"
      >
        <!-- 空状态 -->
        <div v-if="chat.messages.length === 0" class="flex flex-col items-center justify-center h-full text-center">
          <div class="w-20 h-20 rounded-2xl bg-gradient-to-br from-amber-500 to-amber-600 shadow-lg shadow-amber-500/10 flex items-center justify-center mb-6">
            <BookOpen class="w-10 h-10 text-white" />
          </div>
          <h2 class="text-xl font-semibold text-slate-300 mb-2">A3 学习助手</h2>
          <p class="text-slate-500 text-sm max-w-md mb-6">
            我可以帮你生成题目、批改试卷、制作思维导图、检索知识库等。
            <br />输入你的需求开始吧！
          </p>
          <!-- 画像构建快捷入口 -->
          <button
            @click="router.push('/profile')"
            class="flex items-center gap-2 px-5 py-2.5 rounded-xl bg-violet-500/10 border border-violet-500/20 text-violet-300 text-sm hover:bg-violet-500/20 transition-colors"
          >
            <User class="w-4 h-4" />
            构建我的学生画像
          </button>
        </div>

        <!-- 消息列表 -->
        <div v-else class="max-w-3xl mx-auto space-y-2">
          <ChatMessage
            v-for="msg in chat.messages"
            :key="msg.id"
            :message="msg"
            @download="chat.downloadFile"
          />
        </div>
      </div>

      <!-- 输入区域 -->
      <ChatInput
        @send="handleSend"
      />
    </div>

    <!-- 分屏预览面板（右侧滑出） -->
    <SplitPreview />
  </div>
</template>

<style scoped>
.sidebar-enter-active,
.sidebar-leave-active {
  transition: all 0.25s ease;
}
.sidebar-enter-from,
.sidebar-leave-to {
  width: 0;
  opacity: 0;
}
</style>
