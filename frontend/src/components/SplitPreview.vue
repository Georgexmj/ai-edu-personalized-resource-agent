<script setup lang="ts">
import { useChatStore } from '@/stores/chat'
import { X, PanelRightClose, Download } from 'lucide-vue-next'
import PreviewPanel from './PreviewPanel.vue'
import { downloadFileWithAuth } from '@/api'

const chat = useChatStore()

function closeAll() {
  chat.pendingPreviewFiles = []
}

function closeFile(filePath: string) {
  chat.dismissPreviewFile(filePath)
}
</script>

<template>
  <Transition name="split">
    <div
      v-if="chat.pendingPreviewFiles.length > 0"
      class="w-80 bg-slate-900 border-l border-slate-700 flex flex-col flex-shrink-0 overflow-hidden"
    >
      <!-- 头部 -->
      <div class="flex items-center justify-between px-3 py-2 border-b border-slate-700 bg-slate-800/80 flex-shrink-0">
        <span class="text-xs font-medium text-slate-300">
          分屏预览 ({{ chat.pendingPreviewFiles.length }})
        </span>
        <button
          @click="closeAll"
          class="p-1 rounded hover:bg-slate-700 text-slate-400 hover:text-slate-200 transition-colors"
          title="退出分屏预览"
        >
          <PanelRightClose class="w-4 h-4" />
        </button>
      </div>

      <!-- 文件列表 -->
      <div class="flex-1 overflow-y-auto p-2 space-y-2">
        <div
          v-for="(file, i) in chat.pendingPreviewFiles"
          :key="file"
          class="relative rounded-lg border border-slate-700/50 bg-slate-800/30 overflow-hidden"
        >
          <!-- 文件头部（文件名 + 关闭按钮） -->
          <div class="flex items-center justify-between px-3 py-1.5 bg-slate-800/60">
            <span class="text-xs text-slate-400 truncate max-w-[180px]">
              {{ file.split(/[\\/]/).pop() }}
            </span>
            <button
              @click="closeFile(file)"
              class="p-0.5 rounded hover:bg-slate-700 text-slate-500 hover:text-slate-300 transition-colors"
              title="关闭此预览"
            >
              <X class="w-3.5 h-3.5" />
            </button>
          </div>

          <!-- 预览内容 -->
          <PreviewPanel :file-path="file" />

          <!-- 下载按钮 -->
          <div class="px-3 py-1.5 border-t border-slate-700/30">
            <button
              @click="downloadFileWithAuth(file, file.split(/[\\/]/).pop() || 'download')"
              class="flex items-center gap-1.5 px-2.5 py-1 rounded-lg bg-blue-600/80 hover:bg-blue-500 text-white text-xs transition-colors w-full justify-center"
            >
              <Download class="w-3 h-3" />
              下载
            </button>
          </div>
        </div>
      </div>
    </div>
  </Transition>
</template>

<style scoped>
.split-enter-active,
.split-leave-active {
  transition: all 0.3s ease;
}
.split-enter-from,
.split-leave-to {
  width: 0;
  opacity: 0;
  padding: 0;
}
</style>
