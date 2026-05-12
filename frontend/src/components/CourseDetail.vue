<template>
  <div class="course-detail">
    <!-- 顶部导航 -->
    <header class="course-header">
      <div class="header-left">
        <button class="back-btn" @click="goBack">←</button>
        <div class="course-title-section">
          <h1>{{ course.title }}</h1>
          <span class="course-subtitle">资源</span>
        </div>
      </div>
      <div class="header-right">
        <button class="header-action">⚙️ 设置</button>
      </div>
    </header>

    <div class="course-content">
      <!-- 左侧资源面板 -->
      <aside class="left-panel">
        <div class="panel-section">
          <div class="section-header">
            <span class="section-icon">📚</span>
            <span class="section-title">资源</span>
            <span class="section-count">{{ resources.length }}</span>
          </div>
          
          <div v-if="resources.length === 0" class="empty-state">
            <p>目前还没有资源。点击"添加资源"开始。</p>
          </div>
          
          <div v-else class="resource-list">
            <div 
              v-for="resource in resources" 
              :key="resource.id"
              class="resource-item"
              :class="{ active: selectedResource?.id === resource.id }"
              @click="selectResource(resource)"
            >
              <span class="resource-icon">{{ getResourceIcon(resource.type) }}</span>
              <span class="resource-name">{{ resource.name }}</span>
            </div>
          </div>
        </div>

        <div class="panel-section">
          <div class="section-header">
            <span class="section-icon">📝</span>
            <span class="section-title">保存的注释</span>
            <button class="add-btn">+</button>
          </div>
          
          <div v-if="notes.length === 0" class="empty-state">
            <p>还没有任何记录。点击"添加"一个。</p>
          </div>
          
          <div v-else class="notes-list">
            <div 
              v-for="note in notes" 
              :key="note.id"
              class="note-item"
            >
              <span class="note-icon">📌</span>
              <span class="note-name">{{ note.name }}</span>
            </div>
          </div>
        </div>

        <div class="panel-actions">
          <button class="add-resource-btn">
            <span>+</span> 添加资源
          </button>
          <button class="create-outline-btn">
            <span>📋</span> 创建目录
          </button>
        </div>
      </aside>

      <!-- 中间内容区域 -->
      <main class="center-panel">
        <div v-if="!selectedResource" class="content-placeholder">
          <div class="placeholder-icon">📄</div>
          <h3>选择一个资源开始学习</h3>
          <p>从左侧列表选择资源，或使用右侧AI生成器创建新资源</p>
        </div>
        
        <div v-else class="content-viewer">
          <div class="viewer-header">
            <div class="viewer-title">
              <span class="viewer-icon">{{ getResourceIcon(selectedResource.type) }}</span>
              <span>{{ selectedResource.name }}</span>
            </div>
            <div class="viewer-actions">
              <button class="action-btn">编辑</button>
              <button class="action-btn">分享</button>
              <button class="action-btn">删除</button>
            </div>
          </div>
          <div class="viewer-content">
            <pre>{{ selectedResource.content }}</pre>
          </div>
        </div>
      </main>

      <!-- 右侧AI生成器面板 -->
      <aside class="right-panel">
        <div class="panel-header">
          <span class="panel-icon">🤖</span>
          <span class="panel-title">AI生成器</span>
        </div>
        
        <div class="generator-grid">
          <button 
            v-for="tool in aiTools" 
            :key="tool.id"
            class="tool-btn"
            :class="{ disabled: !tool.available }"
            @click="useTool(tool)"
          >
            <span class="tool-icon">{{ tool.icon }}</span>
            <span class="tool-name">{{ tool.name }}</span>
          </button>
        </div>
        
        <div class="save-section">
          <label class="save-checkbox">
            <input type="checkbox" v-model="saveGenerated" />
            <span>已保存的制作</span>
          </label>
          <p v-if="savedItems.length === 0" class="empty-saved">
            还没有存档的作品<br/>生成内容并点击"保存"以保存在这里
          </p>
        </div>
      </aside>
    </div>

    <!-- 底部聊天输入 -->
    <footer class="course-footer">
      <div class="chat-input-wrapper">
        <input 
          v-model="chatMessage" 
          placeholder="问问你的消息来源......"
          @keyup.enter="sendChatMessage"
          class="chat-input"
        />
        <button class="send-chat-btn" @click="sendChatMessage">➤</button>
        <button class="clear-chat-btn">清除聊天</button>
      </div>
      <div class="source-input-wrapper">
        <input 
          v-model="sourceMessage" 
          placeholder="问问你的消息来源......"
          @keyup.enter="sendSourceMessage"
          class="source-input"
        />
        <button class="send-source-btn" @click="sendSourceMessage">➤</button>
      </div>
      <p class="footer-hint">DeepTutor AI 可能出错。如有重要信息，请进行验证。DeepSeek 引擎运行中。</p>
    </footer>
  </div>
</template>

<script setup>
import { ref } from 'vue'

// 课程信息
const course = ref({
  id: 1,
  title: '计算机网络',
  subtitle: '资源'
})

// 资源列表
const resources = ref([])
const selectedResource = ref(null)

// 注释列表
const notes = ref([])

// AI工具
const aiTools = ref([
  { id: 'summary', name: '音频概述', icon: '🎙️', available: true },
  { id: 'video', name: '视频概述', icon: '🎬', available: false },
  { id: 'mindmap', name: '思维导图', icon: '🧠', available: true },
  { id: 'quiz', name: '测验', icon: '📝', available: true },
  { id: 'flashcards', name: '抽认卡', icon: '🃏', available: true },
  { id: 'essay', name: '测验与考试', icon: '📄', available: true },
  { id: 'code', name: '代码助手', icon: '💻', available: true }
])

// 保存选项
const saveGenerated = ref(false)
const savedItems = ref([])

// 聊天消息
const chatMessage = ref('')
const sourceMessage = ref('')

function goBack() {
  // 返回上一页
  window.history.back()
}

function selectResource(resource) {
  selectedResource.value = resource
}

function getResourceIcon(type) {
  const icons = {
    document: '📄',
    audio: '🎙️',
    video: '🎬',
    mindmap: '🧠',
    quiz: '📝',
    flashcards: '🃏',
    code: '💻',
    default: '📚'
  }
  return icons[type] || icons.default
}

function useTool(tool) {
  if (!tool.available) return
  
  const newResource = {
    id: Date.now(),
    name: `${tool.name} - ${new Date().toLocaleString()}`,
    type: tool.id,
    content: `这是通过"${tool.name}"工具生成的内容。\n\n工具ID: ${tool.id}\n生成时间: ${new Date().toISOString()}\n\n内容预览...`
  }
  
  resources.value.push(newResource)
  selectedResource.value = newResource
}

function sendChatMessage() {
  if (!chatMessage.value.trim()) return
  console.log('发送聊天消息:', chatMessage.value)
  chatMessage.value = ''
}

function sendSourceMessage() {
  if (!sourceMessage.value.trim()) return
  console.log('发送来源消息:', sourceMessage.value)
  sourceMessage.value = ''
}
</script>

<style scoped>
.course-detail {
  display: flex;
  flex-direction: column;
  height: 100vh;
  background-color: #ffffff;
}

/* 顶部导航 */
.course-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 16px 24px;
  background-color: #f8fafc;
  border-bottom: 1px solid #e2e8f0;
}

.header-left {
  display: flex;
  align-items: center;
  gap: 16px;
}

.back-btn {
  width: 36px;
  height: 36px;
  border: none;
  background: white;
  border-radius: 8px;
  font-size: 18px;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: background 0.2s;
}

.back-btn:hover {
  background: #f1f5f9;
}

.course-title-section {
  display: flex;
  flex-direction: column;
}

.course-title-section h1 {
  margin: 0;
  font-size: 18px;
  font-weight: 600;
  color: #1e293b;
}

.course-subtitle {
  font-size: 13px;
  color: #64748b;
}

.header-right {
  display: flex;
  gap: 12px;
}

.header-action {
  padding: 8px 16px;
  border: none;
  background: white;
  border-radius: 8px;
  font-size: 14px;
  cursor: pointer;
  transition: background 0.2s;
}

.header-action:hover {
  background: #f1f5f9;
}

/* 内容区域 */
.course-content {
  flex: 1;
  display: flex;
  overflow: hidden;
}

/* 左侧面板 */
.left-panel {
  width: 280px;
  background-color: #f8fafc;
  border-right: 1px solid #e2e8f0;
  display: flex;
  flex-direction: column;
  padding: 16px;
}

.panel-section {
  margin-bottom: 20px;
}

.section-header {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 12px;
}

.section-icon {
  font-size: 16px;
}

.section-title {
  font-size: 14px;
  font-weight: 600;
  color: #1e293b;
}

.section-count {
  margin-left: auto;
  font-size: 12px;
  color: #94a3b8;
  background: white;
  padding: 2px 8px;
  border-radius: 10px;
}

.add-btn {
  margin-left: auto;
  width: 24px;
  height: 24px;
  border: none;
  background: #667eea;
  color: white;
  border-radius: 50%;
  font-size: 14px;
  cursor: pointer;
}

.empty-state {
  padding: 16px;
  background: white;
  border-radius: 8px;
}

.empty-state p {
  margin: 0;
  font-size: 13px;
  color: #94a3b8;
  line-height: 1.5;
}

.resource-list, .notes-list {
  background: white;
  border-radius: 8px;
  overflow: hidden;
}

.resource-item, .note-item {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 10px 12px;
  cursor: pointer;
  transition: background 0.2s;
}

.resource-item:hover, .note-item:hover {
  background: #f8fafc;
}

.resource-item.active {
  background: #e0e7ff;
  border-left: 3px solid #667eea;
}

.resource-icon, .note-icon {
  font-size: 16px;
}

.resource-name, .note-name {
  font-size: 13px;
  color: #334155;
}

.panel-actions {
  margin-top: auto;
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.add-resource-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  padding: 12px;
  border: none;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  color: white;
  border-radius: 8px;
  font-size: 14px;
  font-weight: 500;
  cursor: pointer;
  transition: opacity 0.2s;
}

.add-resource-btn:hover {
  opacity: 0.9;
}

.create-outline-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  padding: 12px;
  border: 1px solid #cbd5e1;
  background: white;
  color: #334155;
  border-radius: 8px;
  font-size: 14px;
  cursor: pointer;
  transition: background 0.2s;
}

.create-outline-btn:hover {
  background: #f8fafc;
}

/* 中间面板 */
.center-panel {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 30px;
  overflow-y: auto;
}

.content-placeholder {
  text-align: center;
  padding: 60px 40px;
}

.placeholder-icon {
  font-size: 64px;
  margin-bottom: 20px;
}

.content-placeholder h3 {
  margin: 0 0 12px 0;
  font-size: 20px;
  font-weight: 600;
  color: #1e293b;
}

.content-placeholder p {
  margin: 0;
  font-size: 14px;
  color: #64748b;
}

.content-viewer {
  width: 100%;
  background: white;
  border-radius: 12px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
  overflow: hidden;
}

.viewer-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 16px 20px;
  border-bottom: 1px solid #e2e8f0;
}

.viewer-title {
  display: flex;
  align-items: center;
  gap: 10px;
}

.viewer-icon {
  font-size: 20px;
}

.viewer-title span:last-child {
  font-size: 15px;
  font-weight: 600;
  color: #1e293b;
}

.viewer-actions {
  display: flex;
  gap: 8px;
}

.action-btn {
  padding: 6px 12px;
  border: none;
  background: #f1f5f9;
  border-radius: 6px;
  font-size: 12px;
  color: #64748b;
  cursor: pointer;
  transition: background 0.2s;
}

.action-btn:hover {
  background: #e2e8f0;
}

.viewer-content {
  padding: 24px;
  max-height: 60vh;
  overflow-y: auto;
}

.viewer-content pre {
  margin: 0;
  font-size: 14px;
  line-height: 1.6;
  color: #334155;
  white-space: pre-wrap;
  word-break: break-all;
}

/* 右侧面板 */
.right-panel {
  width: 280px;
  background-color: #f8fafc;
  border-left: 1px solid #e2e8f0;
  padding: 16px;
  display: flex;
  flex-direction: column;
}

.panel-header {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 20px;
}

.panel-icon {
  font-size: 20px;
}

.panel-title {
  font-size: 15px;
  font-weight: 600;
  color: #1e293b;
}

.generator-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 10px;
}

.tool-btn {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 8px;
  padding: 16px 12px;
  border: none;
  background: white;
  border-radius: 10px;
  cursor: pointer;
  transition: all 0.2s;
}

.tool-btn:hover:not(.disabled) {
  background: #f8fafc;
  transform: translateY(-2px);
}

.tool-btn.disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.tool-icon {
  font-size: 24px;
}

.tool-name {
  font-size: 12px;
  color: #334155;
  text-align: center;
}

.save-section {
  margin-top: auto;
  background: white;
  border-radius: 10px;
  padding: 16px;
}

.save-checkbox {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
  color: #334155;
  cursor: pointer;
  margin-bottom: 12px;
}

.empty-saved {
  margin: 0;
  font-size: 12px;
  color: #94a3b8;
  line-height: 1.5;
}

/* 底部栏 */
.course-footer {
  padding: 12px 24px;
  background-color: #f8fafc;
  border-top: 1px solid #e2e8f0;
}

.chat-input-wrapper {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 10px;
}

.chat-input {
  flex: 1;
  padding: 10px 16px;
  border: 1px solid #e2e8f0;
  border-radius: 20px;
  font-size: 14px;
  outline: none;
  transition: border-color 0.2s;
}

.chat-input:focus {
  border-color: #667eea;
}

.send-chat-btn {
  width: 40px;
  height: 40px;
  border: none;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  color: white;
  border-radius: 50%;
  font-size: 16px;
  cursor: pointer;
}

.clear-chat-btn {
  padding: 8px 16px;
  border: none;
  background: none;
  color: #64748b;
  font-size: 13px;
  cursor: pointer;
}

.source-input-wrapper {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 8px;
}

.source-input {
  flex: 1;
  padding: 10px 16px;
  border: 1px solid #e2e8f0;
  border-radius: 20px;
  font-size: 14px;
  outline: none;
  transition: border-color 0.2s;
}

.source-input:focus {
  border-color: #667eea;
}

.send-source-btn {
  width: 40px;
  height: 40px;
  border: none;
  background: #e2e8f0;
  color: #64748b;
  border-radius: 50%;
  font-size: 16px;
  cursor: pointer;
}

.footer-hint {
  margin: 0;
  font-size: 11px;
  color: #94a3b8;
  text-align: center;
}
</style>
