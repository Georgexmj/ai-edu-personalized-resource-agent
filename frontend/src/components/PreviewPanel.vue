<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { fetchFileWithAuth, downloadFileWithAuth } from '@/api'
import { Download, Eye, Maximize2, Minimize2 } from 'lucide-vue-next'

const props = defineProps<{
  filePath: string
}>()

const loading = ref(true)
const error = ref('')
const previewUrl = ref('')
const fileName = computed(() => props.filePath.split(/[\\/]/).pop() || '')
const ext = computed(() => fileName.value.split('.').pop()?.toLowerCase() || '')
const expanded = ref(false)

const fileType = computed<'image' | 'video' | 'markdown' | 'unknown'>(() => {
  const e = ext.value
  if (['png', 'jpg', 'jpeg', 'gif', 'svg', 'webp'].includes(e)) return 'image'
  if (['mp4', 'webm', 'ogg', 'mov'].includes(e)) return 'video'
  if (['md', 'txt', 'markdown'].includes(e)) return 'markdown'
  return 'unknown'
})

const canPreview = computed(() => fileType.value !== 'unknown')

onMounted(async () => {
  try {
    const blob = await fetchFileWithAuth(props.filePath)
    previewUrl.value = URL.createObjectURL(blob)
  } catch (e: any) {
    error.value = e.message || '加载失败'
  } finally {
    loading.value = false
  }
})

onUnmounted(() => {
  if (previewUrl.value) URL.revokeObjectURL(previewUrl.value)
})

function handleDownload() {
  downloadFileWithAuth(props.filePath, fileName.value)
}
</script>

<template>
  <div
    class="mt-3 border rounded-xl overflow-hidden transition-all duration-300"
    :class="[expanded ? 'fixed inset-4 z-50 bg-slate-900 shadow-2xl' : 'border-slate-700 bg-slate-800/50']"
  >
    <!-- 头部 -->
    <div class="flex items-center justify-between px-4 py-2 border-b border-slate-700 bg-slate-800/80">
      <div class="flex items-center gap-2 text-sm text-slate-300">
        <Eye class="w-4 h-4" />
        <span class="truncate max-w-[180px]">{{ fileName }}</span>
        <span class="text-xs text-slate-500 px-1.5 py-0.5 rounded bg-slate-700">{{ ext.toUpperCase() }}</span>
      </div>
      <div class="flex items-center gap-1">
        <button
          v-if="canPreview"
          @click="expanded = !expanded"
          class="p-1.5 rounded hover:bg-slate-700 text-slate-400 hover:text-slate-200 transition-colors"
          :title="expanded ? '收起' : '放大'"
        >
          <Minimize2 v-if="expanded" class="w-4 h-4" />
          <Maximize2 v-else class="w-4 h-4" />
        </button>
        <button
          @click="handleDownload"
          class="flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-blue-600 hover:bg-blue-500 text-white text-xs font-medium transition-colors"
        >
          <Download class="w-3.5 h-3.5" />
          下载
        </button>
      </div>
    </div>

    <!-- 内容区 -->
    <div :class="expanded ? 'h-[calc(100%-3rem)]' : 'max-h-96'">
      <!-- 加载中 -->
      <div v-if="loading" class="flex items-center justify-center py-12">
        <div class="flex items-center gap-2 text-slate-400">
          <span class="w-2 h-2 bg-slate-500 rounded-full animate-bounce" style="animation-delay: 0ms" />
          <span class="w-2 h-2 bg-slate-500 rounded-full animate-bounce" style="animation-delay: 150ms" />
          <span class="w-2 h-2 bg-slate-500 rounded-full animate-bounce" style="animation-delay: 300ms" />
        </div>
      </div>

      <!-- 错误 -->
      <div v-else-if="error" class="text-red-400 text-sm text-center py-6">加载预览失败: {{ error }}</div>

      <!-- 图片预览 -->
      <div v-else-if="fileType === 'image'" class="flex items-center justify-center p-4">
        <img
          :src="previewUrl"
          :alt="fileName"
          class="rounded-lg object-contain"
          :class="expanded ? 'max-h-full max-w-full' : 'max-h-80 max-w-full'"
        />
      </div>

      <!-- 视频预览 -->
      <div v-else-if="fileType === 'video'" class="p-2">
        <video
          :src="previewUrl"
          controls
          class="w-full rounded-lg"
          :class="expanded ? 'max-h-full' : 'max-h-80'"
        >
          您的浏览器不支持视频播放
        </video>
      </div>

      <!-- Markdown / 文本预览 -->
      <div v-else-if="fileType === 'markdown'" class="p-4 h-full overflow-auto">
        <pre class="text-sm text-slate-300 whitespace-pre-wrap font-mono leading-relaxed">{{ previewUrl ? 'Markdown 文本已加载' : '' }}</pre>
      </div>

      <!-- 未知类型 -->
      <div v-else class="flex items-center justify-center py-10 text-slate-500">
        <p class="text-sm">暂不支持预览此文件类型，请点击下载查看</p>
      </div>
    </div>
  </div>
</template>
