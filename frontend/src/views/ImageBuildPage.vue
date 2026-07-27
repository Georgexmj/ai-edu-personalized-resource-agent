<script setup lang="ts">
import { ref, computed } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { imageStart, imageAnswer, imageSave } from '@/api'
import type { ImageStartResponse } from '@/api'
import { ArrowLeft, Sparkles, User, Loader2, CheckCircle2, RefreshCw, RotateCcw } from 'lucide-vue-next'

const router = useRouter()
const auth = useAuthStore()

// 状态枚举
type Phase = 'idle' | 'building' | 'complete'

const phase = ref<Phase>('idle')
const loading = ref(false)
const error = ref('')
const imageSessionId = ref('')
const currentQuestion = ref('')
const questionIndex = ref(0)
const totalQuestions = 10
const selectedAnswer = ref('')
const flipped = ref(false)
const saving = ref(false)

// 已完成的问题历史
interface AnsweredItem {
  index: number
  question: string
  answer: string
}
const history = ref<AnsweredItem[]>([])

// 所有问题（用于保存 JSON）
const allQuestions = ref<{ question: string; options: string[] }[]>([])

// 最终结果
interface ProfileResult {
  StudentGoodAt?: string
  StudentNeed?: string
  Suggestion?: string
  Situation?: string
}
const result = ref<ProfileResult | null>(null)
// 保存 AI 返回的原始 JSON 字符串
const rawResultJson = ref('')

const progress = computed(() => Math.round((questionIndex.value / totalQuestions) * 100))
const isLastQuestion = computed(() => questionIndex.value === totalQuestions - 1)

const isAnswerValid = computed(() => {
  const a = selectedAnswer.value.trim().toUpperCase()
  return ['A', 'B', 'C', 'D'].includes(a) || a.length > 0
})

// 解析问题文本，提取标题和选项
function parseQuestion(text: string): { title: string; options: { key: string; text: string }[] } | null {
  const lines = text.trim().split('\n')
  if (lines.length === 0) return null

  let title = lines[0].replace(/^Q\d+[:：]\s*/, '').trim()

  const options: { key: string; text: string }[] = []
  for (let i = 1; i < lines.length; i++) {
    const match = lines[i].match(/^([A-D])[.、．]\s*(.+)/)
    if (match) {
      options.push({ key: match[1], text: match[2].trim() })
    }
  }

  if (options.length === 0) {
    title = text.trim()
    return { title, options: [] }
  }

  return { title, options }
}

// 开始构建
async function startBuild() {
  loading.value = true
  error.value = ''
  allQuestions.value = []
  try {
    const res: ImageStartResponse = await imageStart(auth.studentName || undefined)
    imageSessionId.value = res.imageSessionId
    currentQuestion.value = res.question
    questionIndex.value = res.questionIndex
  } catch (e: any) {
    error.value = e.message || '启动画像构建失败'
    return
  } finally {
    loading.value = false
  }
  phase.value = 'building'
}

// 提交答案
async function submitAnswer() {
  if (!isAnswerValid.value) return

  // 记录当前问题的标题和选项
  const parsed = parseQuestion(currentQuestion.value)
  allQuestions.value.push({
    question: parsed?.title || currentQuestion.value,
    options: parsed?.options.map(o => `${o.key}. ${o.text}`) || [],
  })

  loading.value = true
  error.value = ''

  try {
    const res = await imageAnswer(imageSessionId.value, selectedAnswer.value)

    history.value.push({
      index: questionIndex.value,
      question: currentQuestion.value,
      answer: selectedAnswer.value,
    })

    if (res.done) {
      // 完成
      if (res.result) {
        rawResultJson.value = res.result
        try {
          result.value = JSON.parse(res.result)
        } catch {
          result.value = { Situation: res.result }
        }
      }
      phase.value = 'complete'

      // 保存到 JSON 文件
      await saveProfileToFile(res.result || '{}')
    } else {
      currentQuestion.value = res.question || ''
      // 后端返回 questionIndex 是从 1 开始，转为 0-based
      if (res.questionIndex !== undefined) {
        questionIndex.value = res.questionIndex - 1
      } else {
        questionIndex.value = questionIndex.value + 1
      }
    }

    selectedAnswer.value = ''
  } catch (e: any) {
    error.value = e.message || '提交答案失败'
  } finally {
    loading.value = false
  }
}

// 保存画像到后端 JSON 文件
async function saveProfileToFile(rawResult: string) {
  saving.value = true
  try {
    await imageSave({
      studentName: auth.studentName || auth.studentId,
      totalQuestions,
      questions: allQuestions.value,
      answers: history.value.map(h => h.answer),
      result: rawResult,
    })
  } catch {
    // 静默失败，不影响主流程
  } finally {
    saving.value = false
  }
}

// 重新构建
function restart() {
  phase.value = 'idle'
  result.value = null
  history.value = []
  allQuestions.value = []
  selectedAnswer.value = ''
  flipped.value = false
}

function goBack() {
  router.push('/')
}
</script>

<template>
  <div class="h-screen flex flex-col bg-slate-950 overflow-hidden">
    <!-- 顶栏 -->
    <header class="flex items-center justify-between h-14 px-4 bg-slate-900/80 backdrop-blur-sm border-b border-slate-800 flex-shrink-0">
      <button
        @click="goBack"
        class="flex items-center gap-2 text-sm text-slate-400 hover:text-slate-200 transition-colors"
      >
        <ArrowLeft class="w-4 h-4" />
        返回聊天
      </button>
      <span class="text-xs text-slate-500">{{ auth.studentName || auth.studentId }}</span>
    </header>

    <!-- 主内容 -->
    <main class="flex-1 overflow-y-auto">
      <div class="max-w-2xl mx-auto px-4 py-8">
        <!-- 错误提示 -->
        <div
          v-if="error"
          class="mb-6 p-4 rounded-xl bg-red-500/10 border border-red-500/20 text-red-400 text-sm"
        >
          {{ error }}
        </div>

        <!-- ========== 阶段1: 开始页 ========== -->
        <div v-if="phase === 'idle'" class="flex flex-col items-center justify-center min-h-[70vh] text-center">
          <div class="w-20 h-20 rounded-2xl bg-gradient-to-br from-violet-500 to-indigo-600 shadow-lg shadow-violet-500/10 flex items-center justify-center mb-6">
            <User class="w-10 h-10 text-white" />
          </div>
          <h1 class="text-2xl font-bold text-slate-200 mb-3">学生画像构建</h1>
          <p class="text-slate-400 text-sm max-w-sm mb-8">
            通过 10 道选择题，了解你的学习风格、学科偏好、职业兴趣等，生成属于你的专属学习画像。
          </p>
          <button
            @click="startBuild"
            :disabled="loading"
            class="px-8 py-3 rounded-xl bg-gradient-to-r from-violet-500 to-indigo-600 text-white font-medium shadow-lg shadow-violet-500/20 hover:shadow-violet-500/40 transition-all duration-200 disabled:opacity-50 flex items-center gap-2"
          >
            <Loader2 v-if="loading" class="w-5 h-5 animate-spin" />
            <Sparkles v-else class="w-5 h-5" />
            {{ loading ? '启动中...' : '开始构建' }}
          </button>
        </div>

        <!-- ========== 阶段2: 答题中 ========== -->
        <div v-else-if="phase === 'building'">
          <!-- 进度条 -->
          <div class="mb-8">
            <div class="flex items-center justify-between mb-2">
              <span class="text-sm font-medium text-slate-300">学生画像构建</span>
              <span class="text-sm text-slate-500">{{ questionIndex + 1 }} / {{ totalQuestions }}</span>
            </div>
            <div class="h-2 bg-slate-800 rounded-full overflow-hidden">
              <div
                class="h-full bg-gradient-to-r from-violet-500 to-indigo-600 rounded-full transition-all duration-500 ease-out"
                :style="{ width: progress + '%' }"
              />
            </div>
          </div>

          <!-- 当前问题 -->
          <div class="bg-slate-900/60 rounded-2xl border border-slate-800 p-6 mb-6">
            <div class="mb-6">
              <div class="text-lg font-medium text-slate-200 leading-relaxed whitespace-pre-wrap">
                {{ parseQuestion(currentQuestion)?.title || currentQuestion }}
              </div>
            </div>

            <div v-if="parseQuestion(currentQuestion)?.options.length" class="space-y-2">
              <button
                v-for="opt in parseQuestion(currentQuestion)!.options"
                :key="opt.key"
                @click="selectedAnswer = opt.key"
                class="w-full flex items-center gap-3 p-3 rounded-xl text-left transition-all duration-150 border"
                :class="selectedAnswer === opt.key
                  ? 'border-violet-500 bg-violet-500/10 text-violet-200'
                  : 'border-slate-800 bg-slate-800/40 text-slate-400 hover:border-slate-700 hover:text-slate-300'"
              >
                <span
                  class="w-8 h-8 rounded-lg flex items-center justify-center text-sm font-bold flex-shrink-0 transition-colors"
                  :class="selectedAnswer === opt.key
                    ? 'bg-violet-500 text-white'
                    : 'bg-slate-800 text-slate-500'"
                >
                  {{ opt.key }}
                </span>
                <span class="text-sm">{{ opt.text }}</span>
              </button>
            </div>

            <div v-else>
              <textarea
                v-model="selectedAnswer"
                placeholder="请输入你的答案..."
                rows="3"
                class="w-full p-3 rounded-xl bg-slate-800/60 border border-slate-700 text-slate-200 text-sm placeholder-slate-500 focus:outline-none focus:border-violet-500 transition-colors resize-none"
              />
            </div>
          </div>

          <!-- 提交按钮 -->
          <div class="flex justify-end">
            <button
              @click="submitAnswer"
              :disabled="!isAnswerValid || loading"
              class="px-8 py-3 rounded-xl font-medium transition-all duration-200 disabled:opacity-40 disabled:cursor-not-allowed flex items-center gap-2 bg-violet-500 text-white shadow-lg shadow-violet-500/20 hover:shadow-violet-500/40"
            >
              <Loader2 v-if="loading" class="w-5 h-5 animate-spin" />
              {{ loading ? '提交中...' : isLastQuestion ? '提交画像' : '下一题' }}
            </button>
          </div>

          <p v-if="!isAnswerValid && !loading" class="text-xs text-slate-600 text-right mt-2">
            请选择一个选项
          </p>
        </div>

        <!-- ========== 阶段3: 结果页 - 翻转卡片 ========== -->
        <div v-else-if="phase === 'complete'" class="flex flex-col items-center pt-6">
          <!-- 保存状态 -->
          <div v-if="saving" class="mb-4 flex items-center gap-2 text-xs text-slate-500">
            <Loader2 class="w-3 h-3 animate-spin" />
            正在保存画像...
          </div>

          <!-- 完成提示 -->
          <div class="flex items-center gap-3 mb-8 p-4 rounded-xl bg-emerald-500/10 border border-emerald-500/20 w-full max-w-md">
            <CheckCircle2 class="w-6 h-6 text-emerald-400 flex-shrink-0" />
            <div>
              <p class="text-sm font-medium text-emerald-300">画像构建完成！</p>
              <p class="text-xs text-emerald-400/60">共回答了 {{ totalQuestions }} 道题，结果已保存</p>
            </div>
          </div>

          <!-- 翻转卡片容器 -->
          <div class="perspective-1000 w-full max-w-md mb-8">
            <div
              class="card-flip relative w-full cursor-pointer"
              :class="flipped ? 'card-flipped' : ''"
              @click="flipped = !flipped"
              style="min-height: 400px;"
            >
              <!-- 正面 -->
              <div class="card-front absolute inset-0 rounded-2xl p-6 flex flex-col items-center justify-center backface-hidden"
                   style="background: linear-gradient(135deg, #1e1b4b 0%, #312e81 50%, #4338ca 100%); border: 1px solid #4338ca;">
                <!-- 渐变装饰 -->
                <div class="absolute top-0 left-0 right-0 h-1 bg-gradient-to-r from-indigo-500 via-violet-400 to-purple-500 rounded-t-2xl" />

                <div class="w-16 h-16 rounded-full bg-white/10 flex items-center justify-center mb-4 backdrop-blur-sm">
                  <User class="w-8 h-8 text-violet-200" />
                </div>

                <h2 class="text-xl font-bold text-white mb-1">
                  {{ auth.studentName || auth.studentId }}
                </h2>
                <p class="text-sm text-violet-300/80 mb-6">个人学习画像</p>

                <div class="w-full space-y-3 mb-6">
                  <div class="flex justify-between items-center px-4 py-2 rounded-lg bg-white/5">
                    <span class="text-xs text-violet-200/70">完成题数</span>
                    <span class="text-sm font-semibold text-violet-200">{{ totalQuestions }} / {{ totalQuestions }}</span>
                  </div>
                  <div class="flex justify-between items-center px-4 py-2 rounded-lg bg-white/5">
                    <span class="text-xs text-violet-200/70">构建状态</span>
                    <span class="text-sm font-semibold text-emerald-400">已完成</span>
                  </div>
                </div>

                <div class="flex gap-2">
                  <span
                    v-if="result?.StudentGoodAt"
                    class="px-3 py-1 rounded-full text-xs font-medium bg-violet-500/20 text-violet-300"
                  >
                    擅长领域
                  </span>
                  <span
                    v-if="result?.StudentNeed"
                    class="px-3 py-1 rounded-full text-xs font-medium bg-blue-500/20 text-blue-300"
                  >
                    学习需求
                  </span>
                  <span
                    v-if="result?.Suggestion"
                    class="px-3 py-1 rounded-full text-xs font-medium bg-emerald-500/20 text-emerald-300"
                  >
                    学习建议
                  </span>
                </div>

                <p class="text-xs text-violet-300/50 mt-6 flex items-center gap-1">
                  <RefreshCw class="w-3 h-3" />
                  点击翻转查看详情
                </p>
              </div>

              <!-- 背面 -->
              <div class="card-back absolute inset-0 rounded-2xl p-6 overflow-y-auto backface-hidden"
                   style="background: linear-gradient(135deg, #0f172a 0%, #1e293b 50%, #1e1b4b 100%); border: 1px solid #334155;">
                <div class="absolute top-0 left-0 right-0 h-1 bg-gradient-to-r from-purple-500 via-violet-400 to-indigo-500 rounded-t-2xl" />

                <h3 class="text-lg font-bold text-slate-200 mb-4 text-center">{{ auth.studentName }} - 学习画像</h3>

                <div class="space-y-4">
                  <div v-if="result?.StudentGoodAt" class="p-4 rounded-xl bg-violet-500/5 border border-violet-500/20">
                    <h4 class="text-sm font-semibold text-violet-400 mb-2 flex items-center gap-2">
                      <div class="w-1.5 h-4 rounded-full bg-violet-500" />
                      擅长领域
                    </h4>
                    <p class="text-xs text-slate-300 leading-relaxed">{{ result.StudentGoodAt }}</p>
                  </div>

                  <div v-if="result?.StudentNeed" class="p-4 rounded-xl bg-blue-500/5 border border-blue-500/20">
                    <h4 class="text-sm font-semibold text-blue-400 mb-2 flex items-center gap-2">
                      <div class="w-1.5 h-4 rounded-full bg-blue-500" />
                      学习需求
                    </h4>
                    <p class="text-xs text-slate-300 leading-relaxed">{{ result.StudentNeed }}</p>
                  </div>

                  <div v-if="result?.Suggestion" class="p-4 rounded-xl bg-emerald-500/5 border border-emerald-500/20">
                    <h4 class="text-sm font-semibold text-emerald-400 mb-2 flex items-center gap-2">
                      <div class="w-1.5 h-4 rounded-full bg-emerald-500" />
                      学习建议
                    </h4>
                    <p class="text-xs text-slate-300 leading-relaxed">{{ result.Suggestion }}</p>
                  </div>

                  <div v-if="result?.Situation" class="p-4 rounded-xl bg-violet-500/5 border border-violet-500/20">
                    <h4 class="text-sm font-semibold text-violet-400 mb-2 flex items-center gap-2">
                      <div class="w-1.5 h-4 rounded-full bg-violet-500" />
                      综合总结
                    </h4>
                    <p class="text-xs text-slate-300 leading-relaxed">{{ result.Situation }}</p>
                  </div>
                </div>

                <p class="text-xs text-slate-500 mt-4 text-center flex items-center justify-center gap-1">
                  <RefreshCw class="w-3 h-3" />
                  点击翻转返回
                </p>
              </div>
            </div>
          </div>

          <!-- 操作按钮 -->
          <div class="flex items-center gap-3">
            <button
              @click="flipped = !flipped"
              class="px-5 py-3 rounded-xl bg-slate-800 text-slate-300 hover:bg-slate-700 transition-colors flex items-center gap-2 text-sm"
            >
              <RefreshCw class="w-4 h-4" />
              {{ flipped ? '查看正面' : '查看详情' }}
            </button>
            <button
              @click="restart"
              class="px-5 py-3 rounded-xl bg-slate-800 text-slate-300 hover:bg-slate-700 transition-colors flex items-center gap-2 text-sm"
            >
              <RotateCcw class="w-4 h-4" />
              重新构建
            </button>
            <button
              @click="goBack"
              class="px-5 py-3 rounded-xl bg-gradient-to-r from-violet-500 to-indigo-600 text-white font-medium shadow-lg shadow-violet-500/20 hover:shadow-violet-500/40 transition-all flex items-center gap-2 text-sm"
            >
              <ArrowLeft class="w-4 h-4" />
              返回聊天
            </button>
          </div>
        </div>
      </div>
    </main>
  </div>
</template>

<style scoped>
/* 3D 翻转动画 */
.perspective-1000 {
  perspective: 1000px;
}

.card-flip {
  transition: transform 0.7s cubic-bezier(0.4, 0, 0.2, 1);
  transform-style: preserve-3d;
}

.card-flip.card-flipped {
  transform: rotateY(180deg);
}

.card-front,
.card-back {
  backface-visibility: hidden;
  -webkit-backface-visibility: hidden;
}

.card-front {
  z-index: 2;
}

.card-back {
  z-index: 1;
  transform: rotateY(180deg);
}

.backface-hidden {
  backface-visibility: hidden;
  -webkit-backface-visibility: hidden;
}
</style>
