<script setup lang="ts">
import { computed } from 'vue'
import type { Message } from '@/stores/chat'
import MarkdownViewer from './MarkdownViewer.vue'
import PreviewPanel from './PreviewPanel.vue'
import { User, Bot } from 'lucide-vue-next'

const props = defineProps<{ message: Message }>()
defineEmits<{ download: [filePath: string] }>()

const isUser = computed(() => props.message.role === 'user')

// 解析 [FILE]path[/FILE] 标记 + API 返回的 files 数组
function parseContent(content: string): { text: string; files: string[] } {
  const files: string[] = [...(props.message.files || [])]
  const text = content.replace(/\[FILE\](.*?)\[\/FILE\]/g, (_m, path) => {
    files.push(path)
    return ''
  })
  return { text: text.trim(), files: [...new Set(files)] }
}

const parsed = computed(() => parseContent(props.message.content))
</script>

<template>
  <div class="animate-slide-up" :class="isUser ? 'flex justify-end' : 'flex justify-start'">
    <div class="flex gap-3 max-w-[85%]" :class="isUser ? 'flex-row-reverse' : 'flex-row'">
      <!-- 头像 -->
      <div
        class="flex-shrink-0 w-8 h-8 rounded-lg flex items-center justify-center mt-1"
        :class="isUser
          ? 'bg-amber-500/20 text-amber-400'
          : 'bg-slate-700 text-slate-300'"
      >
        <User v-if="isUser" class="w-4 h-4" />
        <Bot v-else class="w-4 h-4" />
      </div>

      <!-- 消息气泡 -->
      <div class="min-w-0">
        <div
          class="px-4 py-3 rounded-2xl text-sm leading-relaxed"
          :class="isUser
            ? 'bg-amber-600 text-white rounded-br-md'
            : 'bg-slate-800 text-slate-200 rounded-bl-md border border-slate-700/50'"
        >
          <!-- 加载动画 -->
          <div v-if="!message.content && !isUser" class="flex items-center gap-1.5 py-1">
            <span class="w-2 h-2 bg-slate-500 rounded-full animate-bounce" style="animation-delay: 0ms" />
            <span class="w-2 h-2 bg-slate-500 rounded-full animate-bounce" style="animation-delay: 150ms" />
            <span class="w-2 h-2 bg-slate-500 rounded-full animate-bounce" style="animation-delay: 300ms" />
          </div>

          <!-- 内容（Markdown 渲染） -->
          <MarkdownViewer
            v-if="parsed.text"
            :content="parsed.text"
            :is-user="isUser"
          />

          <!-- 文件预览面板 -->
          <PreviewPanel
            v-for="(file, i) in parsed.files"
            :key="i"
            :file-path="file"
          />
        </div>
      </div>
    </div>
  </div>
</template>
