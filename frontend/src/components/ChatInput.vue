<script setup lang="ts">
import { ref } from 'vue'
import { useChatStore } from '@/stores/chat'
import { Send, Loader2, Paperclip, X } from 'lucide-vue-next'

const emit = defineEmits<{
  send: [text: string, files: File[]]
}>()

const chat = useChatStore()
const inputText = ref('')
const fileInput = ref<HTMLInputElement | null>(null)
const stagedFiles = ref<File[]>([])

function handleSend() {
  const text = inputText.value.trim()
  if ((!text && stagedFiles.value.length === 0) || chat.sending) return
  emit('send', text, [...stagedFiles.value])
  inputText.value = ''
  stagedFiles.value = []
}

function handleKeydown(e: KeyboardEvent) {
  if (e.key === 'Enter' && !e.shiftKey) {
    e.preventDefault()
    handleSend()
  }
}

function triggerUpload() {
  fileInput.value?.click()
}

function handleFileChange(e: Event) {
  const target = e.target as HTMLInputElement
  const file = target.files?.[0]
  if (!file) return

  const ext = file.name.split('.').pop()?.toLowerCase()
  if (!ext || !['md', 'txt', 'json'].includes(ext)) {
    alert('仅支持 .md / .txt / .json 文件')
    target.value = ''
    return
  }

  stagedFiles.value.push(file)
  target.value = ''
}

function removeStagedFile(index: number) {
  stagedFiles.value.splice(index, 1)
}
</script>

<template>
  <div class="border-t border-slate-800 bg-slate-950/90 backdrop-blur-sm px-4 py-3 flex-shrink-0">
    <div class="max-w-3xl mx-auto">
      <!-- 暂存文件标签 -->
      <div v-if="stagedFiles.length > 0" class="flex flex-wrap gap-2 mb-2">
        <span
          v-for="(file, i) in stagedFiles"
          :key="i"
          class="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg bg-amber-500/10 border border-amber-500/20 text-amber-300 text-xs"
        >
          <Paperclip class="w-3 h-3" />
          <span class="max-w-[120px] truncate">{{ file.name }}</span>
          <button
            @click="removeStagedFile(i)"
            class="p-0.5 rounded hover:bg-amber-500/20 text-amber-400 hover:text-amber-200 transition-colors"
          >
            <X class="w-3 h-3" />
          </button>
        </span>
      </div>

      <!-- 输入框区域 -->
      <div class="flex items-end gap-2 bg-slate-800/80 rounded-2xl border border-slate-700 px-3 py-2
                  focus-within:border-amber-500/50 focus-within:ring-1 focus-within:ring-amber-500/20
                  transition-all duration-200">
        <!-- 上传按钮 -->
        <button
          @click="triggerUpload"
          :disabled="chat.uploading"
          class="p-2 rounded-lg text-slate-400 hover:text-amber-400 hover:bg-slate-700/50
                 transition-colors disabled:opacity-50 flex-shrink-0"
          title="选择文件（暂存到对话框中）"
        >
          <Loader2 v-if="chat.uploading" class="w-5 h-5 animate-spin" />
          <Paperclip v-else class="w-5 h-5" />
        </button>
        <input
          ref="fileInput"
          type="file"
          accept=".md,.txt,.json"
          class="hidden"
          @change="handleFileChange"
        />

        <!-- 文本输入 -->
        <textarea
          v-model="inputText"
          @keydown="handleKeydown"
          placeholder="输入消息... (Enter 发送, Shift+Enter 换行)"
          rows="1"
          class="flex-1 bg-transparent text-slate-100 placeholder-slate-500
                 resize-none outline-none text-sm py-1.5 max-h-32
                 scrollbar-thin"
          :disabled="chat.sending"
        />

        <!-- 发送按钮 -->
        <button
          @click="handleSend"
          :disabled="(!inputText.trim() && stagedFiles.length === 0) || chat.sending"
          class="p-2 rounded-lg transition-all duration-200 flex-shrink-0"
          :class="(inputText.trim() || stagedFiles.length > 0) && !chat.sending
            ? 'bg-amber-500 text-white hover:bg-amber-400 shadow-md shadow-amber-500/20'
            : 'text-slate-500 bg-slate-700/50'"
        >
          <Loader2 v-if="chat.sending" class="w-5 h-5 animate-spin" />
          <Send v-else class="w-5 h-5" />
        </button>
      </div>

      <!-- 提示文字 -->
      <p class="text-xs text-slate-600 text-center mt-2">
        A3 支持出题、批改、思维导图、动画演示、知识库检索等功能
      </p>
    </div>
  </div>
</template>
