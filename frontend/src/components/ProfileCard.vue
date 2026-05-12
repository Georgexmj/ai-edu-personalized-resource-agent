<template>
  <div class="profile-card">
    <div class="card-header">
      <div class="header-icon">👤</div>
      <div class="header-info">
        <h3>学习画像</h3>
        <p class="header-subtitle">个性化学习分析</p>
      </div>
    </div>
    
    <div v-if="profile" class="profile-content">
      <div class="profile-stats">
        <div class="stat-item">
          <div class="stat-value">{{ getProgressPercent(profile.learning_progress) }}</div>
          <div class="stat-label">学习进度</div>
        </div>
        <div class="stat-item">
          <div class="stat-value">{{ getLevel(profile.knowledge_base) }}</div>
          <div class="stat-label">知识水平</div>
        </div>
      </div>
      
      <div class="progress-bar">
        <div class="progress-fill" :style="{ width: getProgressPercent(profile.learning_progress) }"></div>
      </div>
      
      <div class="profile-details">
        <div v-for="(value, key) in displayFields" :key="key" class="detail-item">
          <div class="detail-icon">{{ getIcon(key) }}</div>
          <div class="detail-info">
            <span class="detail-label">{{ formatKey(key) }}</span>
            <span class="detail-value">{{ value || '未评估' }}</span>
          </div>
        </div>
      </div>
    </div>
    
    <div v-else class="empty-state">
      <div class="empty-icon">📋</div>
      <p>暂无学习画像数据</p>
      <p class="empty-hint">开始对话以构建您的学习画像</p>
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'

const props = defineProps({
  profile: {
    type: Object,
    default: null
  }
})

const keyMap = {
  knowledge_base: '知识基础',
  learning_goal: '学习目标',
  cognitive_style: '认知风格',
  weak_points: '薄弱知识点',
  learning_habit: '学习习惯',
  preferred_format: '偏好资源形式',
  learning_progress: '学习进度',
  interest_direction: '兴趣方向',
  name: '姓名',
  age: '年龄',
  major: '专业',
  grade: '年级'
}

const iconMap = {
  knowledge_base: '📚',
  learning_goal: '🎯',
  cognitive_style: '🧠',
  weak_points: '⚠️',
  learning_habit: '⏰',
  preferred_format: '📄',
  interest_direction: '❤️',
  name: '👤',
  major: '🏫',
  grade: '📊'
}

const displayFields = computed(() => {
  if (!props.profile) return {}
  const fields = ['learning_goal', 'cognitive_style', 'weak_points', 'learning_habit', 'preferred_format', 'interest_direction']
  const result = {}
  fields.forEach(field => {
    if (props.profile[field]) {
      result[field] = props.profile[field]
    }
  })
  return result
})

function formatKey(key) {
  return keyMap[key] || key.replace(/_/g, ' ')
}

function getIcon(key) {
  return iconMap[key] || '📌'
}

function getProgressPercent(progress) {
  if (!progress) return '0%'
  if (typeof progress === 'string' && progress.includes('%')) return progress
  return `${progress}%`
}

function getLevel(base) {
  if (!base) return '-'
  const levels = {
    '零基础': '入门',
    '初级': '初级',
    '中级': '中级',
    '高级': '高级',
    '精通': '精通'
  }
  return levels[base] || base
}
</script>

<style scoped>
.profile-card {
  background: rgba(255, 255, 255, 0.08);
  border-radius: 16px;
  padding: 20px;
  border: 1px solid rgba(255, 255, 255, 0.1);
  margin-bottom: 20px;
}

.card-header {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 20px;
}

.header-icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
}

.header-info h3 {
  margin: 0;
  font-size: 16px;
  font-weight: 600;
  color: white;
}

.header-subtitle {
  margin: 4px 0 0 0;
  font-size: 12px;
  color: rgba(255, 255, 255, 0.6);
}

.profile-stats {
  display: flex;
  gap: 16px;
  margin-bottom: 16px;
}

.stat-item {
  flex: 1;
  background: rgba(255, 255, 255, 0.05);
  border-radius: 12px;
  padding: 12px;
  text-align: center;
}

.stat-value {
  font-size: 24px;
  font-weight: 700;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  -webkit-background-clip: text;
  -webkit-text-fill-color: transparent;
  background-clip: text;
}

.stat-label {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.6);
  margin-top: 4px;
}

.progress-bar {
  height: 6px;
  background: rgba(255, 255, 255, 0.1);
  border-radius: 3px;
  overflow: hidden;
  margin-bottom: 20px;
}

.progress-fill {
  height: 100%;
  background: linear-gradient(90deg, #667eea 0%, #764ba2 100%);
  border-radius: 3px;
  transition: width 0.5s ease;
}

.profile-details {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.detail-item {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  background: rgba(255, 255, 255, 0.05);
  border-radius: 10px;
}

.detail-icon {
  font-size: 18px;
}

.detail-info {
  display: flex;
  flex-direction: column;
}

.detail-label {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.5);
}

.detail-value {
  font-size: 13px;
  color: white;
  font-weight: 500;
}

.empty-state {
  text-align: center;
  padding: 30px 20px;
}

.empty-icon {
  font-size: 40px;
  margin-bottom: 12px;
}

.empty-state p {
  margin: 0;
  color: rgba(255, 255, 255, 0.7);
  font-size: 14px;
}

.empty-hint {
  font-size: 12px !important;
  color: rgba(255, 255, 255, 0.5) !important;
  margin-top: 8px !important;
}
</style>
