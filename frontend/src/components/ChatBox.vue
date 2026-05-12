<template>
  <div class="chat-box">
    <div class="messages" ref="messagesContainer">
      <div v-for="(msg, index) in messages" :key="index" :class="['message', msg.role, msg.type]">
        <div class="message-avatar">
          <span v-if="msg.role === 'user'" class="avatar-icon user-icon">👤</span>
          <span v-else-if="msg.type === 'welcome'" class="avatar-icon welcome-icon">🧠</span>
          <span v-else-if="msg.type === 'profile'" class="avatar-icon profile-icon">📊</span>
          <span v-else-if="msg.type === 'resource'" class="avatar-icon resource-icon">📚</span>
          <span v-else-if="msg.type === 'path'" class="avatar-icon path-icon">🗺️</span>
          <span v-else class="avatar-icon default-icon">🤖</span>
        </div>
        <div class="message-body">
          <div v-if="msg.type === 'welcome'" class="welcome-bubble">
            <div class="welcome-header">
              <span class="welcome-title">{{ msg.content.split('！')[0] }}！</span>
            </div>
            <div class="welcome-body" v-html="formatWelcomeContent(msg.content)"></div>
          </div>
          <div v-else class="message-content" v-html="formatMessage(msg.content)"></div>
          
          <!-- 学习画像详情卡片 -->
          <div v-if="msg.type === 'profile' && msg.data" class="data-card profile-card">
            <div class="card-header">
              <span class="card-icon">📊</span>
              <span class="card-title">学习画像详情</span>
            </div>
            <div class="profile-content">
              <div v-for="(value, key) in msg.data" :key="key" class="profile-item">
                <span class="profile-label">{{ formatKey(key) }}</span>
                <span class="profile-value">{{ value }}</span>
              </div>
            </div>
          </div>

          <!-- 资源详情卡片 -->
          <div v-if="msg.type === 'resource' && msg.data" class="data-card resource-card">
            <div class="card-header">
              <span class="card-icon">📦</span>
              <span class="card-title">{{ msg.data.name }}</span>
            </div>
            <div class="resource-content">
              <pre>{{ msg.data.data?.content || msg.data.data }}</pre>
            </div>
          </div>

          <!-- 学习路径卡片 -->
          <div v-if="msg.type === 'path' && msg.data" class="data-card path-card">
            <div class="card-header">
              <span class="card-icon">🗓️</span>
              <span class="card-title">个性化学习路径</span>
            </div>
            <div class="path-timeline">
              <div v-for="(day, dayIndex) in msg.data" :key="dayIndex" class="timeline-item">
                <div class="timeline-dot"></div>
                <div class="timeline-content">
                  <div class="timeline-header">
                    <span class="timeline-day">第 {{ dayIndex + 1 }} 天</span>
                    <span class="timeline-duration">{{ day.duration }}</span>
                  </div>
                  <div class="timeline-goal">🎯 {{ day.goal }}</div>
                  <div class="timeline-details">📚 {{ day.content }}</div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
    
    <div class="input-area">
      <div class="input-wrapper">
        <div class="quick-actions">
          <button 
            v-for="action in quickActions" 
            :key="action.key"
            @click="sendQuickAction(action.prompt)"
            class="quick-btn"
            :title="action.label"
          >
            <span>{{ action.icon }}</span>
          </button>
        </div>
        <el-input
          v-model="inputMessage"
          placeholder="输入您的学习需求..."
          @keyup.enter="sendMessage"
          class="chat-input"
        />
        <el-button @click="sendMessage" class="send-btn" type="primary" :disabled="!inputMessage.trim()">
          <span class="send-icon">➤</span>
        </el-button>
      </div>
      <div class="input-hint">
        💡 尝试："我想学习Python"、"帮我生成TCP/IP学习资料"、"规划我的学习路径"
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, nextTick, watch } from 'vue'

const props = defineProps({
  messages: {
    type: Array,
    default: () => []
  }
})

const emit = defineEmits(['send-message', 'submit-quiz'])
const inputMessage = ref('')
const messagesContainer = ref(null)

const quickActions = [
  { key: 'profile', icon: '👤', label: '构建学习画像', prompt: '请帮我构建学习画像' },
  { key: 'resource', icon: '📚', label: '生成学习资源', prompt: '请为我生成学习资源' },
  { key: 'path', icon: '🗺️', label: '规划学习路径', prompt: '请帮我规划学习路径' },
  { key: 'quiz', icon: '📝', label: '智能测验', prompt: '请给我出一些测验题目' }
]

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

function formatKey(key) {
  return keyMap[key] || key.replace(/_/g, ' ')
}

function sendMessage() {
  if (inputMessage.value.trim()) {
    emit('send-message', inputMessage.value)
    inputMessage.value = ''
  }
}

function sendQuickAction(prompt) {
  inputMessage.value = prompt
  sendMessage()
}

function formatMessage(content) {
  if (!content) return ''
  let formatted = content
    .replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>')
    .replace(/\n\n/g, '</p><p>')
    .replace(/\n/g, '<br>')
  return `<p>${formatted}</p>`
}

function formatWelcomeContent(content) {
  const parts = content.split('！')
  if (parts.length > 1) {
    return parts.slice(1).join('！').replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>')
      .replace(/\n\n/g, '</p><p>')
      .replace(/\n/g, '<br>')
  }
  return content.replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>')
    .replace(/\n\n/g, '</p><p>')
    .replace(/\n/g, '<br>')
}

function scrollToBottom() {
  nextTick(() => {
    if (messagesContainer.value) {
      messagesContainer.value.scrollTop = messagesContainer.value.scrollHeight
    }
  })
}

watch(() => props.messages.length, () => {
  scrollToBottom()
})

defineExpose({ scrollToBottom })
</script>

<style scoped>
.chat-box {
  display: flex;
  flex-direction: column;
  height: 100%;
  background: rgba(255, 255, 255, 0.95);
  backdrop-filter: blur(10px);
  border-radius: 20px;
  box-shadow: 0 10px 40px rgba(0, 0, 0, 0.08);
  overflow: hidden;
}

.messages {
  flex: 1;
  overflow-y: auto;
  padding: 24px;
  background: linear-gradient(180deg, #fafbfc 0%, #ffffff 100%);
}

.messages::-webkit-scrollbar {
  width: 6px;
}

.messages::-webkit-scrollbar-track {
  background: #f1f5f9;
  border-radius: 3px;
}

.messages::-webkit-scrollbar-thumb {
  background: #cbd5e1;
  border-radius: 3px;
}

.messages::-webkit-scrollbar-thumb:hover {
  background: #94a3b8;
}

.message {
  display: flex;
  gap: 14px;
  margin-bottom: 24px;
  animation: fadeInUp 0.4s ease-out;
}

@keyframes fadeInUp {
  from {
    opacity: 0;
    transform: translateY(15px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

.message-avatar {
  width: 44px;
  height: 44px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  position: relative;
}

.avatar-icon {
  font-size: 22px;
}

.user-icon {
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  padding: 8px;
  border-radius: 50%;
}

.welcome-icon {
  background: linear-gradient(135deg, #11998e 0%, #38ef7d 100%);
  padding: 8px;
  border-radius: 50%;
}

.profile-icon {
  background: linear-gradient(135deg, #f093fb 0%, #f5576c 100%);
  padding: 8px;
  border-radius: 50%;
}

.resource-icon {
  background: linear-gradient(135deg, #4facfe 0%, #00f2fe 100%);
  padding: 8px;
  border-radius: 50%;
}

.path-icon {
  background: linear-gradient(135deg, #43e97b 0%, #38f9d7 100%);
  padding: 8px;
  border-radius: 50%;
}

.default-icon {
  background: linear-gradient(135deg, #a8edea 0%, #fed6e3 100%);
  padding: 8px;
  border-radius: 50%;
}

.message.user .message-avatar {
  order: 2;
}

.message.user .message-body {
  order: 1;
  margin-left: auto;
}

.message-body {
  max-width: 70%;
}

.message-content {
  padding: 14px 20px;
  border-radius: 20px;
  font-size: 15px;
  line-height: 1.7;
  word-break: break-word;
  position: relative;
}

.message.user .message-content {
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  color: white;
  border-bottom-right-radius: 6px;
  box-shadow: 0 4px 15px rgba(102, 126, 234, 0.3);
}

.message.assistant .message-content {
  background: #ffffff;
  color: #374151;
  border: 1px solid #e5e7eb;
  border-bottom-left-radius: 6px;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.04);
}

.welcome-bubble {
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  border-radius: 20px;
  overflow: hidden;
  box-shadow: 0 8px 30px rgba(102, 126, 234, 0.35);
  color: white;
}

.welcome-header {
  padding: 16px 20px 12px;
  border-bottom: 1px solid rgba(255, 255, 255, 0.2);
}

.welcome-title {
  font-size: 16px;
  font-weight: 600;
}

.welcome-body {
  padding: 16px 20px;
  font-size: 15px;
  line-height: 1.8;
}

.welcome-body strong {
  color: #fef3c7;
}

.data-card {
  margin-top: 14px;
  border-radius: 16px;
  overflow: hidden;
  animation: slideIn 0.3s ease-out;
}

@keyframes slideIn {
  from {
    opacity: 0;
    transform: translateX(-10px);
  }
  to {
    opacity: 1;
    transform: translateX(0);
  }
}

.card-header {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 14px 16px;
  font-weight: 600;
  font-size: 14px;
}

.profile-card {
  background: #ffffff;
  border: 1px solid #f093fb;
}

.profile-card .card-header {
  background: linear-gradient(135deg, #f093fb 0%, #f5576c 100%);
  color: white;
}

.profile-content {
  padding: 16px;
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 12px;
}

.profile-item {
  background: #fdf2f8;
  padding: 10px 12px;
  border-radius: 10px;
}

.profile-label {
  display: block;
  font-size: 12px;
  color: #9ca3af;
  margin-bottom: 4px;
}

.profile-value {
  font-size: 13px;
  font-weight: 500;
  color: #374151;
}

.resource-card {
  background: #ffffff;
  border: 1px solid #4facfe;
}

.resource-card .card-header {
  background: linear-gradient(135deg, #4facfe 0%, #00f2fe 100%);
  color: white;
}

.resource-content {
  padding: 14px;
  background: #f0f9ff;
  border-top: 1px solid #e0f2fe;
}

.resource-content pre {
  margin: 0;
  font-size: 13px;
  line-height: 1.6;
  color: #374151;
  white-space: pre-wrap;
  word-break: break-all;
  max-height: 250px;
  overflow-y: auto;
}

.path-card {
  background: #ffffff;
  border: 1px solid #43e97b;
}

.path-card .card-header {
  background: linear-gradient(135deg, #43e97b 0%, #38f9d7 100%);
  color: #1f2937;
}

.path-timeline {
  padding: 12px 16px;
  position: relative;
}

.path-timeline::before {
  content: '';
  position: absolute;
  left: 11px;
  top: 20px;
  bottom: 20px;
  width: 2px;
  background: linear-gradient(180deg, #43e97b 0%, #38f9d7 100%);
}

.timeline-item {
  display: flex;
  gap: 16px;
  padding: 10px 0;
  position: relative;
}

.timeline-dot {
  width: 16px;
  height: 16px;
  border-radius: 50%;
  background: linear-gradient(135deg, #43e97b 0%, #38f9d7 100%);
  border: 3px solid #ffffff;
  box-shadow: 0 0 0 2px #dcfce7;
  flex-shrink: 0;
  z-index: 1;
}

.timeline-content {
  flex: 1;
  background: #f0fdf4;
  padding: 12px;
  border-radius: 10px;
}

.timeline-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 6px;
}

.timeline-day {
  font-weight: 600;
  color: #166534;
  font-size: 13px;
}

.timeline-duration {
  font-size: 12px;
  color: #65a30d;
  background: rgba(101, 163, 13, 0.1);
  padding: 2px 8px;
  border-radius: 10px;
}

.timeline-goal {
  font-size: 14px;
  font-weight: 500;
  color: #1f2937;
  margin-bottom: 4px;
}

.timeline-details {
  font-size: 13px;
  color: #6b7280;
  line-height: 1.5;
}

.input-area {
  padding: 16px 24px;
  background: #ffffff;
  border-top: 1px solid #e5e7eb;
}

.input-wrapper {
  display: flex;
  align-items: center;
  gap: 12px;
}

.quick-actions {
  display: flex;
  gap: 8px;
}

.quick-btn {
  width: 40px;
  height: 40px;
  border-radius: 12px;
  border: none;
  background: #f3f4f6;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 18px;
  cursor: pointer;
  transition: all 0.3s ease;
}

.quick-btn:hover {
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  transform: translateY(-2px);
  box-shadow: 0 4px 12px rgba(102, 126, 234, 0.3);
}

.chat-input {
  flex: 1;
  border-radius: 24px;
  border: 2px solid #e5e7eb;
  transition: all 0.3s ease;
  padding: 12px 20px;
}

.chat-input:focus {
  border-color: #667eea;
  box-shadow: 0 0 0 4px rgba(102, 126, 234, 0.1);
}

.send-btn {
  width: 48px;
  height: 48px;
  border-radius: 50%;
  padding: 0;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  border: none;
  transition: all 0.3s ease;
  display: flex;
  align-items: center;
  justify-content: center;
}

.send-btn:hover:not(:disabled) {
  transform: translateY(-2px) scale(1.05);
  box-shadow: 0 6px 20px rgba(102, 126, 234, 0.4);
}

.send-btn:disabled {
  opacity: 0.5;
}

.send-icon {
  font-size: 18px;
}

.input-hint {
  text-align: center;
  margin-top: 12px;
  font-size: 13px;
  color: #9ca3af;
}
</style>
