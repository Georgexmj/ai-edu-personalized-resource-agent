<template>
  <el-card class="quiz-panel">
    <template #header>
      <span>在线答题</span>
    </template>
    <div v-if="quiz && quiz.length > 0" class="quiz-content">
      <el-form @submit.prevent="submitQuiz">
        <el-form-item v-for="(item, index) in quiz" :key="index" :label="(index + 1) + '. ' + item.question">
          <el-radio-group v-model="answers['q' + index]">
            <el-radio
              v-for="(option, oIndex) in item.options"
              :key="oIndex"
              :label="String.fromCharCode(65 + oIndex)"
            >
              {{ option }}
            </el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="submitQuiz">提交答案</el-button>
        </el-form-item>
      </el-form>
    </div>
    <el-empty v-else description="暂无测验题目" />
  </el-card>
</template>

<script setup>
import { ref } from 'vue'

defineProps({
  quiz: {
    type: Array,
    default: () => []
  }
})

const emit = defineEmits(['submit-quiz'])
const answers = ref({})

function submitQuiz() {
  emit('submit-quiz', answers.value)
}
</script>

<style scoped>
.quiz-panel {
  margin-top: 20px;
}
</style>