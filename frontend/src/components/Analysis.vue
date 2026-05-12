<template>
  <div class="analysis-page">
    <!-- 页面头部 -->
    <div class="analysis-header">
      <div class="header-left">
        <button class="back-btn" @click="goBack">←</button>
        <span class="course-name">{{ course?.title }}</span>
        <!-- <span class="course-subtitle">资源</span> -->
      </div>
    </div>
    
    <!-- 主内容区域 -->
    <div class="analysis-content">
      <!-- 左侧资源面板 -->
      <div class="resource-panel">
        <div class="panel-header">
          <span class="panel-title">资源</span>
        </div>
        <div class="resource-info">
          <span class="resource-count">{{ totalResources }} 个可用资源</span>
        </div>
        
        <!-- 主要材料 -->
        <div class="resource-tree">
          <div 
            class="tree-item expandable"
            @contextmenu.prevent="showContextMenu($event, 'folder', 'materials', '主要材料')"
          >
            <button class="expand-btn" @click="toggleExpand('materials')">
              <span class="expand-icon" :class="{ rotated: !expandedSections.materials }">▼</span>
            </button>
            <span class="tree-icon folder-blue">📁</span>
            <span class="tree-label">主要材料</span>
            <span class="tree-count-right">{{ mainFolderResources }}</span>
          </div>
          <div v-show="expandedSections.materials" class="tree-children">
            <!-- 显示主目录下的资源 -->
            <div v-if="mainFolderResources > 0" class="resource-items">
              <div 
                v-for="resource in mainFolder?.resources" 
                :key="resource.id"
                class="tree-item resource-item"
                draggable="true"
                @dragstart="handleDragStart($event, resource)"
                @contextmenu.prevent="showContextMenu($event, 'resource', resource.id, resource.title)"
              >
                <span class="tree-icon file-icon">📄</span>
                <span class="tree-label">{{ resource.title }}</span>
              </div>
            </div>
            
            <!-- 显示用户创建的文件夹 -->
            <div v-for="folder in userFolders" :key="folder.id">
              <div 
                class="tree-item folder-item"
                @contextmenu.prevent="showContextMenu($event, 'folder', folder.id, folder.name)"
              >
                <button class="expand-btn" @click="toggleExpand('materials')">
                  <span class="expand-icon" :class="{ rotated: !expandedSections.materials }">▼</span>
                </button>
                <span class="tree-icon folder-blue">📁</span>
                <span class="tree-label">{{ folder.name }}</span>
                <span class="tree-count-right">{{ folder.resources.length }}</span>
              </div>
              <!-- 显示文件夹内的资源 -->
              <div v-if="folder.resources.length > 0" class="resource-items">
                <div 
                  v-for="resource in folder.resources" 
                  :key="resource.id"
                  class="tree-item resource-item"
                  draggable="true"
                  @dragstart="handleDragStart($event, resource)"
                  @contextmenu.prevent="showContextMenu($event, 'resource', resource.id, resource.title)"
                >
                  <span class="tree-icon file-icon">📄</span>
                  <span class="tree-label">{{ resource.title }}</span>
                </div>
              </div>
            </div>
            <div v-if="userFolders.length === 0 && mainFolderResources === 0" class="empty-folder">
              <span class="empty-text">空目录</span>
            </div>
          </div>
        </div>
        
        <!-- 保存的注释 -->
        <div class="resource-tree">
          <div 
            class="tree-item expandable"
            @contextmenu.prevent="showContextMenu($event, 'notes', 'notes', '保存的注释')"
          >
            <button class="expand-btn" @click="toggleExpand('notes')">
              <span class="expand-icon" :class="{ rotated: !expandedSections.notes }">▼</span>
            </button>
            <span class="tree-icon folder-blue">📁</span>
            <span class="tree-label">保存的注释</span>
            <span class="tree-count-right">{{ notes.length }}</span>
            <button class="add-note-btn" @click="showNoteModal = true">+</button>
          </div>
          <div v-show="expandedSections.notes" class="tree-children">
            <div 
              v-for="note in notes" 
              :key="note.id"
              class="note-item"
            >
              <span class="note-title">{{ note.title }}</span>
              <span class="note-date">{{ note.createdAt }}</span>
            </div>
            <div v-if="notes.length === 0" class="empty-notes">
              <p>还没有任何记录。点击+添加一个。</p>
            </div>
          </div>
        </div>
        
        <div class="resource-actions">
          <button class="resource-btn primary" @click="openAddResourceModal">+ 添加资源</button>
          <button class="resource-btn outline" @click="showCreateFolderModal = true">创建目录</button>
        </div>
      </div>
      
      <!-- 右键菜单 -->
      <div 
        v-if="showContextMenuFlag" 
        class="context-menu"
        :style="{ left: contextMenuPos.x + 'px', top: contextMenuPos.y + 'px' }"
        @click.stop
      >
        <button class="context-menu-item" @click="handleRename">
          <span class="context-icon">✏️</span>
          <span>更名</span>
        </button>
        <button class="context-menu-item delete" @click="handleDelete">
          <span class="context-icon">🗑️</span>
          <span>删除</span>
        </button>
      </div>
      
      <!-- 删除确认弹窗 -->
      <div v-if="showDeleteModal" class="modal-overlay">
        <div class="modal-content delete-modal">
          <h3 class="delete-title">删除目录</h3>
          <p class="delete-message">
            你确定要删除“{{ contextMenuData.name }}”吗？这也会删除该目录内的所有源。这一行为无法撤销。
          </p>
          <div class="delete-actions">
            <button class="delete-btn cancel" @click="cancelDelete">取消</button>
            <button class="delete-btn confirm" @click="confirmDelete">删除</button>
          </div>
        </div>
      </div>
      
      <!-- 添加资源弹窗 -->
      <div v-if="showAddResourceModal" class="modal-overlay" @click.self="closeAddResourceModal">
        <div class="modal-content resource-modal">
          <div class="modal-header">
            <h3>增加资源</h3>
            <p class="modal-subtitle">上传材料供AI分析和参考。</p>
            <button class="modal-close" @click="closeAddResourceModal">×</button>
          </div>
          <div class="modal-body">
            <!-- 标签页 -->
            <div class="resource-tabs">
              <button 
                class="tab-btn" 
                :class="{ active: activeResourceTab === 'file' }"
                @click="activeResourceTab = 'file'"
              >
                档案
              </button>
              <button 
                class="tab-btn" 
                :class="{ active: activeResourceTab === 'text' }"
                @click="activeResourceTab = 'text'"
              >
                正文
              </button>
              <button 
                class="tab-btn" 
                :class="{ active: activeResourceTab === 'link' }"
                @click="activeResourceTab = 'link'"
              >
                链接
              </button>
            </div>
            
            <!-- 表单内容 -->
            <div class="resource-form">
              <!-- 标题 -->
              <div class="form-group">
                <label class="form-label">标题</label>
                <input 
                  type="text" 
                  class="form-input" 
                  v-model="resourceTitle" 
                  placeholder="例如：讲义笔记 第一周"
                />
              </div>
              
              <!-- 目录选择 -->
              <div class="form-group">
                <label class="form-label">目录（可选）</label>
                <select class="form-select" v-model="resourceFolder">
                  <option value="materials">主目录</option>
                  <option v-for="folder in userFolders" :key="folder.id" :value="folder.id">
                    {{ folder.name }}
                  </option>
                </select>
              </div>
              
              <!-- 子目录选择（仅档案和正文） -->
              <div v-if="activeResourceTab !== 'link'" class="form-group">
                <label class="form-label">子目录（可选）</label>
                <select class="form-select" v-model="resourceSubfolder">
                  <option value="">全目录</option>
                  <option value="week1">第一周</option>
                  <option value="week2">第二周</option>
                  <option value="week3">第三周</option>
                </select>
              </div>
              
              <!-- 档案上传 -->
              <div v-if="activeResourceTab === 'file'" class="form-group">
                <label class="form-label">文件</label>
                <div class="file-upload-area" :class="{ 'has-file': selectedFile }" @click="triggerFileSelect">
                  <input 
                    ref="fileInputRef"
                    type="file" 
                    class="file-input"
                    @change="handleFileSelect"
                    accept=".pdf,.docx,.xlsx,.pptx,.txt,.zip,.rar"
                  />
                  <div class="upload-icon">{{ selectedFile ? '✅' : '📁' }}</div>
                  <span class="upload-text">{{ selectedFile ? selectedFile.name : '点击选择文件' }}</span>
                  <span class="upload-hint">{{ selectedFile ? '点击更换文件' : 'PDF, Word, PowerPoint, Excel, 文本, 代码, 压缩' }}</span>
                </div>
              </div>
              
              <!-- 正文内容 -->
              <div v-if="activeResourceTab === 'text'" class="form-group">
                <label class="form-label">内容</label>
                <textarea 
                  class="form-textarea" 
                  v-model="resourceContent" 
                  placeholder="在这里粘贴文本内容……"
                  rows="6"
                ></textarea>
              </div>
              
              <!-- 链接网址 -->
              <div v-if="activeResourceTab === 'link'" class="form-group">
                <label class="form-label">网址</label>
                <input 
                  type="url" 
                  class="form-input" 
                  v-model="resourceUrl" 
                  placeholder="https://……"
                />
                <span class="form-hint">支持Github、网站文章等。</span>
              </div>
            </div>
            
            <!-- 底部按钮 -->
            <div class="resource-actions">
              <button class="resource-add-btn" @click="addResource">添加资源</button>
            </div>
          </div>
        </div>
      </div>
      
      <!-- 笔记编辑弹窗 -->
      <div v-if="showNoteModal" class="modal-overlay" @click.self="showNoteModal = false">
        <div class="modal-content note-modal" :class="{ fullscreen: isFullscreen }">
          <div class="modal-header">
            <input 
              type="text" 
              class="note-title-input" 
              v-model="noteTitle" 
              placeholder="注释标题"
            />
            <div class="header-actions">
              <button class="header-btn" title="分享">↗</button>
              <button class="header-btn expand-btn" @click="toggleFullscreen" title="扩展">
                {{ isFullscreen ? '↔' : '↗' }}
              </button>
              <button class="save-btn" @click="saveNote">
                <span class="save-icon">📋</span>
                <span>保存</span>
              </button>
              <button class="modal-close" @click="showNoteModal = false">×</button>
            </div>
          </div>
          <div class="modal-body">
            <div class="toolbar">
              <div class="toolbar-left">
                <div class="preset-dropdown">
                  <button class="preset-btn" @click="showPresets = !showPresets">
                    <span>T 预设</span>
                    <span class="dropdown-arrow">▼</span>
                  </button>
                  <div v-if="showPresets" class="preset-menu">
                    <button 
                      v-for="preset in presets" 
                      :key="preset.id"
                      class="preset-item"
                      @click="applyPreset(preset)"
                    >
                      {{ preset.name }}
                    </button>
                  </div>
                </div>
              </div>
              <div class="toolbar-center">
                <button class="tool-btn" @click="formatText('bold')" title="加粗">B</button>
                <button class="tool-btn" @click="formatText('italic')" title="斜体">I</button>
                <button class="tool-btn" @click="formatText('underline')" title="下划线">U</button>
                <div class="tool-dropdown highlight-dropdown">
                  <button class="tool-btn dropdown-btn" @click="formatText('highlight')" title="高亮">🖍️</button>
                  <div v-if="showHighlightMenu" class="dropdown-menu highlight-menu">
                    <button class="dropdown-item" style="background-color: #ef4444;" @click="formatText('highlightRed')">红色</button>
                    <button class="dropdown-item" style="background-color: #fef08a;" @click="formatText('highlightYellow')">黄色</button>
                    <button class="dropdown-item" style="background-color: #60a5fa;" @click="formatText('highlightBlue')">蓝色</button>
                  </div>
                </div>
                <div class="tool-divider"></div>
                <div class="tool-dropdown list-dropdown">
                  <button class="tool-btn dropdown-btn" @click="formatText('list')" title="列表">☰</button>
                  <div v-if="showListMenu" class="dropdown-menu list-menu">
                    <button class="dropdown-item" @click="formatText('unorderedList')">无序列表</button>
                    <button class="dropdown-item" @click="formatText('orderedList')">有序列表</button>
                  </div>
                </div>
                <button class="tool-btn" @click="formatText('quote')" title="引用">❝</button>
              </div>
              <div class="toolbar-right">
                <button class="tool-btn ai-tools-btn" @click="showAIHelper = !showAIHelper">
                  <span class="ai-icon">✨</span>
                  AI助手
                </button>
              </div>
            </div>
            <div class="editor-container">
              <div 
                ref="editorRef"
                class="note-editor"
                contenteditable="true"
                @input="syncNoteContent"
                placeholder="开始编写你的注释..."
              ></div>
            </div>
          </div>
          <div class="modal-footer">
            <span class="char-count">{{ noteContent.length }} 字</span>
          </div>
        </div>
      </div>
      
      <!-- 创建目录弹窗 -->
      <div v-if="showCreateFolderModal" class="modal-overlay" @click.self="showCreateFolderModal = false">
        <div class="modal-content folder-modal">
          <div class="modal-header">
            <h3>创建新目录</h3>
            <button class="modal-close" @click="showCreateFolderModal = false">×</button>
          </div>
          <div class="modal-body">
            <p class="modal-desc">将资料整理到文件夹中，以便更好地组织。</p>
            <div class="form-group">
              <label class="form-label">目录名称</label>
              <input 
                type="text" 
                class="form-input" 
                v-model="newFolderName"
                placeholder="例如，第一周，考试准备，作业"
              />
            </div>
          </div>
          <div class="modal-footer">
            <button class="modal-btn outline" @click="showCreateFolderModal = false">取消</button>
            <button class="modal-btn primary" @click="createFolder">创作</button>
          </div>
        </div>
      </div>
      
      <!-- 中间内容区域 -->
      <div class="content-panel">
        <button class="summary-btn">总结关键概念</button>
        
        <div class="chat-area">
          <div class="empty-chat">
            <p>点击"总结关键概念"开始分析课程内容</p>
          </div>
        </div>
        
        <div class="chat-input-container">
          <input 
            type="text" 
            class="chat-input" 
            placeholder="问问你的消息来源......"
            v-model="chatMessage"
            @keyup.enter="sendMessage"
          />
          <button class="send-btn" @click="sendMessage">✈️</button>
        </div>
        
        <p class="chat-hint">SmartAdapt Lynx AI 可能会犯错。在重要场景，请进行验证。通过继续，即表示同意。</p>
      </div>
      
      <!-- 右侧AI生成器面板 -->
      <div class="ai-panel">
        <h3 class="ai-title">AI生成器</h3>
        <div class="ai-tools">
          <button 
            class="ai-tool-btn" 
            @dragover="handleDragOver" 
            @dragleave="handleDragLeave"
            @drop="handleDrop($event, '音频概述')"
          >🎙️ 音频概述</button>
          <button class="ai-tool-btn disabled">� 视频概述</button>
          <button 
            class="ai-tool-btn" 
            @dragover="handleDragOver" 
            @dragleave="handleDragLeave"
            @drop="handleDrop($event, '思维导图')"
          >🧠 思维导图</button>
          <button 
            class="ai-tool-btn" 
            @dragover="handleDragOver" 
            @dragleave="handleDragLeave"
            @drop="handleDrop($event, '报告')"
          >� 报告</button>
          <button 
            class="ai-tool-btn" 
            @dragover="handleDragOver" 
            @dragleave="handleDragLeave"
            @drop="handleDrop($event, '抽认卡')"
          >✅ 抽认卡</button>
          <button 
            class="ai-tool-btn" 
            @dragover="handleDragOver" 
            @dragleave="handleDragLeave"
            @drop="handleDrop($event, '测验与考试')"
          >📝 测验与考试</button>
          <button 
            class="ai-tool-btn" 
            @dragover="handleDragOver" 
            @dragleave="handleDragLeave"
            @drop="handleDrop($event, '模拟器')"
          >🖥️ 模拟器</button>
        </div>
        
        <div class="ai-divider"></div>
        
        <div class="saved-section">
          <label class="saved-checkbox">
            <input type="checkbox" />
            <span>已保存的创作</span>
          </label>
          <div class="empty-saved">
            <p>还没有存档的作品</p>
            <p>生成内容并点击"保存"以保留在这里</p>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { reactive, ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'

const props = defineProps({
  courseId: {
    type: [String, Number],
    default: null
  }
})

const emit = defineEmits(['addResource'])

const router = useRouter()

const chatMessage = ref('')
const chatMessage2 = ref('')

const expandedSections = reactive({
  materials: true,
  notes: true
})

const showCreateFolderModal = ref(false)
const newFolderName = ref('')
const folders = ref([
  { id: 'materials', name: '主要材料', resources: [] }
])

const showContextMenuFlag = ref(false)
const contextMenuPos = reactive({ x: 0, y: 0 })
const contextMenuData = reactive({
  type: '',
  id: '',
  name: ''
})

const showNoteModal = ref(false)
const showPresets = ref(false)
const showAIHelper = ref(false)
const showDeleteModal = ref(false)
const showAddResourceModal = ref(false)
const isFullscreen = ref(false)
const showHighlightMenu = ref(false)
const showListMenu = ref(false)
const noteTitle = ref('')
const noteContent = ref('')
const notes = ref([])

const activeResourceTab = ref('file') // file, text, link
const resourceTitle = ref('')
const resourceFolder = ref('materials')
const resourceSubfolder = ref('')
const resourceUrl = ref('')
const resourceContent = ref('')
const selectedFile = ref(null)
const fileInputRef = ref(null)
const draggedResource = ref(null)

const presets = [
  { id: 1, name: '简要说明', template: '<h2>主题概述</h2>\n\n<p>......</p>\n\n<h3>关键概念</h3>\n\n<ul>\n<li>概念A</li>\n<li>概念B</li>\n<li>概念A</li>\n</ul>\n\n<h3>摘要</h3>\n\n<p>......</p>' },
  { id: 2, name: '详细学习笔记', template: '<h2>主题概述</h2>\n\n<p>......</p>\n\n<h3>关键概念</h3>\n\n<ul>\n<li>关键点1</li>\n<li>关键点二</li>\n<li>关键点二</li>\n</ul>\n\n<h3>摘要</h3>\n\n<p>......</p>' },
  { id: 3, name: 'Flashcard Draft', template: '<h2>问题</h2>\n\n<p>......</p>\n\n<h3>答案</h3>\n\n<p>......</p>\n\n<h3>提示</h3>\n\n<p>......</p>' }
]

const courses = ref([])

onMounted(() => {
  const saved = localStorage.getItem('courses')
  if (saved) {
    courses.value = JSON.parse(saved)
  }
  
  document.addEventListener('click', (e) => {
    const target = e.target
    if (!target.closest('.highlight-dropdown') && !target.closest('.toolbar-center')) {
      showHighlightMenu.value = false
    }
    if (!target.closest('.list-dropdown') && !target.closest('.toolbar-center')) {
      showListMenu.value = false
    }
  })
})

const course = computed(() => {
  if (!props.courseId) return null
  return courses.value.find(c => c.id == props.courseId)
})

const mainFolder = computed(() => {
  return folders.value.find(f => f.id === 'materials')
})

const mainFolderResources = computed(() => {
  return mainFolder.value ? mainFolder.value.resources.length : 0
})

const totalResources = computed(() => {
  return folders.value.reduce((total, folder) => total + folder.resources.length, 0)
})

const userFolders = computed(() => {
  return folders.value.filter(f => f.id !== 'materials')
})

function toggleExpand(section) {
  expandedSections[section] = !expandedSections[section]
}

function sendMessage() {
  if (chatMessage.value.trim()) {
    console.log('发送消息:', chatMessage.value)
    chatMessage.value = ''
  }
}

function sendMessage2() {
  if (chatMessage2.value.trim()) {
    console.log('发送消息:', chatMessage2.value)
    chatMessage2.value = ''
  }
}

function goBack() {
  router.push('/')
}

function toggleFullscreen() {
  isFullscreen.value = !isFullscreen.value
}

function openAddResourceModal() {
  showAddResourceModal.value = true
  activeResourceTab.value = 'file'
  resourceTitle.value = ''
  resourceFolder.value = 'materials'
  resourceSubfolder.value = ''
  resourceUrl.value = ''
  resourceContent.value = ''
  selectedFile.value = null
}

function closeAddResourceModal() {
  showAddResourceModal.value = false
}

function addResource() {
  if (!resourceTitle.value.trim()) {
    alert('请输入标题')
    return
  }
  
  const resource = {
    id: Date.now(),
    title: resourceTitle.value.trim(),
    type: activeResourceTab.value,
    url: activeResourceTab.value === 'link' ? resourceUrl.value : null,
    content: activeResourceTab.value === 'text' ? resourceContent.value : null,
    fileName: selectedFile.value ? selectedFile.value.name : null,
    addedAt: new Date().toISOString()
  }
  
  const folder = folders.value.find(f => f.id === resourceFolder.value)
  if (folder) {
    folder.resources.push(resource)
  }
  
  showAddResourceModal.value = false
  alert('资源添加成功！')
}

function triggerFileSelect() {
  fileInputRef.value?.click()
}

function handleDragStart(event, resource) {
  draggedResource.value = resource
  event.dataTransfer.effectAllowed = 'copy'
  event.dataTransfer.setData('text/plain', JSON.stringify(resource))
}

function handleDragOver(event) {
  event.preventDefault()
  event.dataTransfer.dropEffect = 'copy'
  const target = event.target
  if (target.classList.contains('ai-tool-btn') && !target.classList.contains('disabled')) {
    target.classList.add('drag-over')
  }
}

function handleDragLeave(event) {
  const target = event.target
  if (target.classList.contains('ai-tool-btn')) {
    target.classList.remove('drag-over')
  }
}

function handleDrop(event, toolType) {
  event.preventDefault()
  const target = event.target
  if (target.classList.contains('ai-tool-btn')) {
    target.classList.remove('drag-over')
  }
  const resourceData = event.dataTransfer.getData('text/plain')
  if (resourceData && draggedResource.value) {
    const resource = JSON.parse(resourceData)
    alert(`已将资源"${resource.title}"拖入${toolType}工具！`)
    draggedResource.value = null
  }
}

function handleFileSelect(event) {
  selectedFile.value = event.target.files[0]
}

function createFolder() {
  if (newFolderName.value.trim()) {
    folders.value.push({
      id: Date.now(),
      name: newFolderName.value.trim(),
      resources: []
    })
    showCreateFolderModal.value = false
    newFolderName.value = ''
    alert('目录创建成功！')
  } else {
    alert('请输入目录名称')
  }
}

function showContextMenu(event, type, id, name) {
  contextMenuPos.x = event.clientX
  contextMenuPos.y = event.clientY
  contextMenuData.type = type
  contextMenuData.id = id
  contextMenuData.name = name
  showContextMenuFlag.value = true
  
  document.addEventListener('click', closeContextMenu)
}

function closeContextMenu() {
  showContextMenuFlag.value = false
  document.removeEventListener('click', closeContextMenu)
}

function handleRename() {
  const newName = prompt(`请输入新名称：`, contextMenuData.name)
  if (newName && newName.trim()) {
    if (contextMenuData.type === 'folder' && contextMenuData.id !== 'materials') {
      const folder = folders.value.find(f => f.id === contextMenuData.id)
      if (folder) {
        folder.name = newName.trim()
      }
    }
    alert('重命名成功！')
  }
  closeContextMenu()
}

function handleDelete() {
  if (contextMenuData.type === 'folder' && contextMenuData.id !== 'materials') {
    showDeleteModal.value = true
  } else {
    alert('此项目不能删除')
  }
  closeContextMenu()
}

function confirmDelete() {
  if (contextMenuData.type === 'folder' && contextMenuData.id !== 'materials') {
    folders.value = folders.value.filter(f => f.id !== contextMenuData.id)
    showDeleteModal.value = false
    alert('删除成功！')
  }
}

function cancelDelete() {
  showDeleteModal.value = false
}

function addResourceToFolder(folderId, resource) {
  const folder = folders.value.find(f => f.id === folderId)
  if (folder) {
    folder.resources.push({
      id: Date.now(),
      ...resource
    })
  }
}

function applyPreset(preset) {
  const editor = document.querySelector('.note-editor')
  if (editor) {
    editor.innerHTML = preset.template
    noteContent.value = editor.innerHTML
  }
  showPresets.value = false
}

function formatText(type) {
  const editor = document.querySelector('.note-editor')
  if (!editor) return
  
  editor.focus()
  
  switch (type) {
    case 'bold':
      applyFormat('bold')
      break
    case 'italic':
      applyFormat('italic')
      break
    case 'underline':
      applyFormat('underline')
      break
    case 'highlight':
      const selection = window.getSelection()
      if (selection.rangeCount && selection.getRangeAt(0).toString()) {
        document.execCommand('removeFormat', false)
        syncNoteContent()
        return
      }
      showHighlightMenu.value = !showHighlightMenu.value
      showListMenu.value = false
      return
    case 'list':
      showListMenu.value = !showListMenu.value
      showHighlightMenu.value = false
      return
    case 'quote':
      applyFormat('blockquote')
      break
    case 'header':
      applyFormat('header')
      break
    case 'orderedList':
      applyFormat('insertOrderedList')
      showListMenu.value = false
      break
    case 'unorderedList':
      applyFormat('insertUnorderedList')
      showListMenu.value = false
      break
    case 'highlightRed':
      applyFormat('highlight', '#ef4444')
      showHighlightMenu.value = false
      break
    case 'highlightYellow':
      applyFormat('highlight', '#fef08a')
      showHighlightMenu.value = false
      break
    case 'highlightBlue':
      applyFormat('highlight', '#60a5fa')
      showHighlightMenu.value = false
      break
  }
  
  syncNoteContent()
}

function applyFormat(formatType, color = '#fef08a') {
  const selection = window.getSelection()
  if (!selection.rangeCount) return
  
  const range = selection.getRangeAt(0)
  const selectedText = range.toString()
  
  if (formatType === 'bold') {
    if (document.queryCommandState('bold')) {
      document.execCommand('bold', false)
      return
    }
    if (document.execCommand('bold', false)) {
      return
    }
    const bold = document.createElement('strong')
    range.surroundContents(bold)
  } else if (formatType === 'italic') {
    if (document.queryCommandState('italic')) {
      document.execCommand('italic', false)
      return
    }
    if (document.execCommand('italic', false)) {
      return
    }
    const italic = document.createElement('em')
    range.surroundContents(italic)
  } else if (formatType === 'underline') {
    if (document.queryCommandState('underline')) {
      document.execCommand('underline', false)
      return
    }
    if (document.execCommand('underline', false)) {
      return
    }
    const underline = document.createElement('u')
    range.surroundContents(underline)
  } else if (formatType === 'highlight') {
    const parentMark = findParentNode(selection.anchorNode, 'mark')
    if (parentMark) {
      unWrapElement(parentMark)
      syncNoteContent()
      return
    }
    const parentSpan = findParentNode(selection.anchorNode, 'span')
    if (parentSpan && parentSpan.style && parentSpan.style.backgroundColor) {
      unWrapElement(parentSpan)
      syncNoteContent()
      return
    }
    const selectedText = range.toString()
    if (selectedText) {
      const spans = editor.querySelectorAll('span')
      for (const span of spans) {
        if (span.style.backgroundColor && isTextInElement(selectedText, span)) {
          unWrapElement(span)
          syncNoteContent()
          return
        }
      }
    }
    if (document.execCommand('hiliteColor', false, color)) {
      syncNoteContent()
      return
    }
    const mark = document.createElement('mark')
    mark.style.backgroundColor = color
    mark.style.padding = '2px 4px'
    mark.style.borderRadius = '2px'
    range.surroundContents(mark)
  } else if (formatType === 'insertUnorderedList') {
    document.execCommand('insertUnorderedList', false)
  } else if (formatType === 'insertOrderedList') {
    document.execCommand('insertOrderedList', false)
  } else if (formatType === 'blockquote') {
    const parentBlockquote = findParentNode(selection.anchorNode, 'blockquote')
    if (parentBlockquote) {
      unWrapElement(parentBlockquote)
      return
    }
    const blockquote = document.createElement('blockquote')
    if (selectedText) {
      blockquote.innerHTML = `"${selectedText}"`
      range.deleteContents()
      range.insertNode(blockquote)
    } else {
      blockquote.innerHTML = `"引用文本"`
      range.insertNode(blockquote)
    }
  } else if (formatType === 'header') {
    const parentHeader = findParentNode(selection.anchorNode, 'h2')
    if (parentHeader) {
      unWrapElement(parentHeader)
      return
    }
    const h2 = document.createElement('h2')
    if (selectedText) {
      h2.textContent = selectedText
      range.deleteContents()
      range.insertNode(h2)
    } else {
      h2.textContent = '标题'
      range.insertNode(h2)
    }
  }
}

function findParentNode(node, tagName) {
  let current = node
  while (current && current.nodeType === Node.ELEMENT_NODE) {
    if (current.tagName && current.tagName.toLowerCase() === tagName.toLowerCase()) {
      return current
    }
    current = current.parentNode
  }
  return null
}

function unWrapElement(element) {
  const parent = element.parentNode
  while (element.firstChild) {
    parent.insertBefore(element.firstChild, element)
  }
  parent.removeChild(element)
}

function isTextInElement(text, element) {
  return element.textContent && element.textContent.includes(text)
}

function removeHighlightFromSelection() {
  const selection = window.getSelection()
  if (!selection.rangeCount) return false
  
  const range = selection.getRangeAt(0)
  const selectedText = range.toString()
  
  if (!selectedText) return false
  
  const editor = document.querySelector('.note-editor')
  if (!editor) return false
  
  const elementsWithBg = editor.querySelectorAll('[style*="background-color"], mark')
  
  for (const element of elementsWithBg) {
    if (element.textContent && element.textContent.includes(selectedText)) {
      unWrapElement(element)
      return true
    }
  }
  
  return false
}

function syncNoteContent() {
  const editor = document.querySelector('.note-editor')
  if (editor) {
    noteContent.value = editor.innerHTML
  }
}

function saveNote() {
  if (noteContent.value.trim()) {
    notes.value.push({
      id: Date.now(),
      title: noteTitle.value.trim() || '无标题',
      content: noteContent.value.trim(),
      createdAt: new Date().toLocaleString()
    })
    showNoteModal.value = false
    noteTitle.value = ''
    noteContent.value = ''
    alert('注释保存成功！')
  } else {
    alert('请输入注释内容')
  }
}
</script>

<style scoped>
/* 页面容器 */
.analysis-page {
  width: 100%;
  min-height: 100vh;
  background: #f8fafc;
}

/* 弹窗遮罩 */
.modal-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
}

/* 弹窗内容 */
.modal-content {
  background: white;
  border-radius: 16px;
  width: 90%;
  max-width: 420px;
  overflow: hidden;
  box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.25);
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 20px 24px;
  border-bottom: 1px solid #f1f5f9;
}

.modal-header h3 {
  margin: 0;
  font-size: 18px;
  font-weight: 600;
  color: #0f172a;
}

.modal-close {
  width: 28px;
  height: 28px;
  background: #f1f5f9;
  border: none;
  border-radius: 50%;
  font-size: 16px;
  color: #64748b;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
}

.modal-body {
  padding: 24px;
}

.modal-desc {
  font-size: 14px;
  color: #64748b;
  margin: 0 0 20px 0;
}

.form-group {
  margin-bottom: 16px;
}

.form-label {
  display: block;
  font-size: 14px;
  font-weight: 500;
  color: #334155;
  margin-bottom: 8px;
}

.form-input {
  width: 100%;
  padding: 12px 16px;
  border: 2px solid #e2e8f0;
  border-radius: 12px;
  font-size: 14px;
  background: #f8fafc;
  transition: all 0.2s ease;
  box-sizing: border-box;
}

.form-input:focus {
  outline: none;
  border-color: #8b5cf6;
  background: white;
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.1);
}

.form-input::placeholder {
  color: #94a3b8;
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
  padding: 16px 24px;
  border-top: 1px solid #f1f5f9;
  background: #fafafa;
}

.modal-btn {
  padding: 10px 20px;
  border-radius: 10px;
  font-size: 14px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.2s ease;
  border: 1px solid #e2e8f0;
}

.modal-btn.outline {
  background: white;
  color: #64748b;
}

.modal-btn.outline:hover {
  background: #f8fafc;
}

.modal-btn.primary {
  background: #8b5cf6;
  border-color: #8b5cf6;
  color: white;
}

.modal-btn.primary:hover {
  background: #7c3aed;
}

/* 右键菜单 */
.context-menu {
  position: fixed;
  background: white;
  border-radius: 8px;
  box-shadow: 0 10px 40px rgba(0, 0, 0, 0.15);
  padding: 4px;
  min-width: 120px;
  z-index: 2000;
}

.context-menu-item {
  display: flex;
  align-items: center;
  gap: 8px;
  width: 100%;
  padding: 8px 12px;
  border: none;
  background: none;
  border-radius: 4px;
  font-size: 13px;
  color: #334155;
  cursor: pointer;
  transition: background 0.15s ease;
  text-align: left;
}

.context-menu-item:hover {
  background: #f1f5f9;
}

.context-menu-item.delete {
  color: #ef4444;
}

.context-menu-item.delete:hover {
  background: #fef2f2;
}

.context-icon {
  font-size: 14px;
}

/* 更多按钮 */
.more-btn {
  width: 24px;
  height: 24px;
  background: none;
  border: none;
  border-radius: 4px;
  font-size: 14px;
  color: #94a3b8;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  opacity: 0;
  transition: all 0.2s ease;
  margin-left: auto;
}

.tree-item:hover .more-btn {
  opacity: 1;
}

.more-btn:hover {
  background: #f1f5f9;
  color: #64748b;
}

/* 树项目计数 */
.tree-count {
  font-size: 11px;
  color: #94a3b8;
  background: #f1f5f9;
  padding: 2px 8px;
  border-radius: 10px;
  margin-left: auto;
}

/* 右侧计数 */
.tree-count-right {
  font-size: 14px;
  color: #64748b;
  margin-left: auto;
}

/* 蓝色文件夹图标 */
.folder-blue {
  filter: hue-rotate(180deg) saturate(1.5);
}

/* 空目录 */
.empty-folder {
  padding-left: 40px;
  padding-top: 8px;
  padding-bottom: 8px;
}

.empty-text {
  font-size: 12px;
  color: #94a3b8;
}

/* 笔记项 */
.note-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 10px 12px;
  margin: 4px 0;
  background: #f8fafc;
  border-radius: 8px;
}

.note-title {
  font-size: 13px;
  color: #334155;
  flex: 1;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.note-date {
  font-size: 11px;
  color: #94a3b8;
  margin-left: 12px;
}

/* 空注释状态 */
.empty-notes {
  padding: 16px;
}

.empty-notes p {
  margin: 0;
  font-size: 12px;
  color: #94a3b8;
  line-height: 1.6;
}

/* 删除确认弹窗 */
.delete-modal {
  width: 480px;
  padding: 24px;
}

.delete-title {
  font-size: 18px;
  font-weight: 600;
  color: #1e293b;
  margin: 0 0 12px 0;
}

.delete-message {
  font-size: 14px;
  color: #64748b;
  line-height: 1.8;
  margin: 0 0 24px 0;
}

.delete-actions {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
}

.delete-btn {
  padding: 10px 24px;
  border-radius: 8px;
  font-size: 14px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.2s ease;
}

.delete-btn.cancel {
  background: white;
  border: 1px solid #e2e8f0;
  color: #475569;
}

.delete-btn.cancel:hover {
  background: #f8fafc;
  border-color: #cbd5e1;
}

.delete-btn.confirm {
  background: #dc2626;
  border: none;
  color: white;
}

.delete-btn.confirm:hover {
  background: #b91c1c;
}

/* 添加资源弹窗 */
.resource-modal {
  width: 500px;
}

.resource-modal .modal-header {
  padding: 20px 24px;
  border-bottom: 1px solid #f1f5f9;
}

.resource-modal .modal-header h3 {
  font-size: 18px;
  font-weight: 600;
  color: #1e293b;
  margin: 0 0 6px 0;
}

.modal-subtitle {
  font-size: 13px;
  color: #94a3b8;
  margin: 0;
}

.resource-tabs {
  display: flex;
  gap: 8px;
  padding: 16px 24px;
  border-bottom: 1px solid #f1f5f9;
}

.tab-btn {
  flex: 1;
  padding: 10px 16px;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  font-size: 14px;
  font-weight: 500;
  color: #64748b;
  cursor: pointer;
  transition: all 0.2s ease;
}

.tab-btn:hover {
  background: #f1f5f9;
}

.tab-btn.active {
  background: white;
  border-color: #8b5cf6;
  color: #8b5cf6;
}

.resource-form {
  padding: 20px 24px;
}

.form-group {
  margin-bottom: 16px;
}

.form-label {
  display: block;
  font-size: 13px;
  font-weight: 500;
  color: #475569;
  margin-bottom: 6px;
}

.form-input,
.form-select {
  width: 100%;
  padding: 10px 12px;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  font-size: 14px;
  color: #1e293b;
  background: white;
  outline: none;
  transition: border-color 0.2s ease;
  box-sizing: border-box;
}

.form-input:focus,
.form-select:focus {
  border-color: #8b5cf6;
}

.form-input::placeholder {
  color: #94a3b8;
}

.form-textarea {
  width: 100%;
  padding: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  font-size: 14px;
  color: #1e293b;
  background: white;
  outline: none;
  resize: vertical;
  transition: border-color 0.2s ease;
  box-sizing: border-box;
  font-family: inherit;
}

.form-textarea:focus {
  border-color: #8b5cf6;
}

.form-textarea::placeholder {
  color: #94a3b8;
}

.form-hint {
  display: block;
  font-size: 12px;
  color: #94a3b8;
  margin-top: 6px;
}

.file-upload-area {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 32px;
  border: 2px dashed #cbd5e1;
  border-radius: 12px;
  background: #fafafa;
  cursor: pointer;
  transition: all 0.2s ease;
}

.file-upload-area:hover {
  border-color: #8b5cf6;
  background: #f5f3ff;
}

.file-upload-area.has-file {
  border-color: #22c55e;
  background: #f0fdf4;
}

.file-upload-area.has-file:hover {
  border-color: #16a34a;
  background: #dcfce7;
}

.file-input {
  display: none;
}

.upload-icon {
  font-size: 32px;
  margin-bottom: 12px;
}

.upload-text {
  font-size: 14px;
  font-weight: 500;
  color: #475569;
  margin-bottom: 6px;
}

.upload-hint {
  font-size: 12px;
  color: #94a3b8;
}

.resource-actions {
  display: flex;
  justify-content: flex-end;
  padding: 16px 24px;
  border-top: 1px solid #f1f5f9;
}

.resource-add-btn {
  padding: 10px 24px;
  background: #8b5cf6;
  border: none;
  border-radius: 8px;
  font-size: 14px;
  font-weight: 500;
  color: white;
  cursor: pointer;
  transition: background 0.2s ease;
}

.resource-add-btn:hover {
  background: #7c3aed;
}

/* 注释计数 */
.notes-count {
  font-size: 12px;
  color: #94a3b8;
  background: #f1f5f9;
  padding: 2px 8px;
  border-radius: 10px;
  margin-left: 8px;
}

/* 笔记弹窗 */
.note-modal {
  width: 90%;
  max-width: 700px;
  max-height: 80vh;
  transition: all 0.3s ease;
}

.note-modal.fullscreen {
  width: 95%;
  max-width: none;
  max-height: 95vh;
}

.note-modal .modal-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  background: #f8fafc;
  padding: 12px 16px;
  border-bottom: 1px solid #e2e8f0;
}

.note-title-input {
  flex: 1;
  background: none;
  border: none;
  font-size: 16px;
  font-weight: 500;
  color: #1e293b;
  outline: none;
}

.note-title-input::placeholder {
  color: #94a3b8;
}

.header-actions {
  display: flex;
  align-items: center;
  gap: 8px;
}

.header-btn {
  width: 32px;
  height: 32px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 6px;
  font-size: 14px;
  cursor: pointer;
  transition: all 0.2s ease;
}

.header-btn:hover {
  background: #f1f5f9;
  border-color: #cbd5e1;
}

.save-btn {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 8px 16px;
  background: #8b5cf6;
  border: none;
  border-radius: 8px;
  font-size: 13px;
  font-weight: 500;
  color: white;
  cursor: pointer;
  transition: all 0.2s ease;
}

.save-btn:hover {
  background: #7c3aed;
}

.save-icon {
  font-size: 12px;
}

.note-modal .modal-body {
  padding: 0;
}

.toolbar {
  display: flex;
  align-items: center;
  padding: 12px 16px;
  border-bottom: 1px solid #f1f5f9;
  background: white;
  gap: 16px;
}

.toolbar-left {
  display: flex;
  align-items: center;
  gap: 8px;
}

.toolbar-center {
  display: flex;
  align-items: center;
  gap: 4px;
  margin-left: auto;
}

.toolbar-right {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-left: auto;
}

.tool-divider {
  width: 1px;
  height: 20px;
  background: #e2e8f0;
  margin: 0 8px;
}

.preset-dropdown {
  position: relative;
}

.preset-btn {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 6px 12px;
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 6px;
  font-size: 13px;
  color: #334155;
  cursor: pointer;
  transition: all 0.2s ease;
}

.preset-btn:hover {
  background: #f8fafc;
  border-color: #cbd5e1;
}

.dropdown-arrow {
  font-size: 10px;
  color: #64748b;
}

.preset-menu {
  position: absolute;
  top: calc(100% + 4px);
  left: 0;
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  box-shadow: 0 10px 25px rgba(0, 0, 0, 0.1);
  min-width: 140px;
  z-index: 10;
}

.preset-item {
  display: block;
  width: 100%;
  padding: 10px 14px;
  background: none;
  border: none;
  text-align: left;
  font-size: 13px;
  color: #334155;
  cursor: pointer;
  transition: background 0.15s ease;
}

.preset-item:hover {
  background: #f8fafc;
}

.tool-btn {
  width: 32px;
  height: 32px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 6px;
  font-size: 14px;
  cursor: pointer;
  transition: all 0.2s ease;
}

.tool-btn:hover {
  background: #f8fafc;
  border-color: #cbd5e1;
}

.tool-dropdown {
  position: relative;
  display: inline-block;
}

.dropdown-menu {
  position: absolute;
  top: calc(100% + 4px);
  left: 0;
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.1);
  padding: 4px;
  z-index: 100;
  min-width: 100px;
}

.dropdown-item {
  display: block;
  width: 100%;
  padding: 8px 12px;
  border: none;
  background: none;
  border-radius: 4px;
  font-size: 13px;
  color: #334155;
  cursor: pointer;
  text-align: left;
  transition: background 0.2s ease;
}

.dropdown-item:hover {
  background: #f8fafc;
}

.highlight-menu .dropdown-item {
  color: white;
}

.highlight-menu .dropdown-item:hover {
  opacity: 0.8;
}

.ai-tools-btn {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 6px 12px;
  background: #f5f3ff;
  border-color: #8b5cf6;
  color: #7c3aed;
}

.ai-tools-btn:hover {
  background: #ede9fe;
}

.ai-icon {
  font-size: 12px;
}

.editor-container {
  position: relative;
  width: 100%;
  height: 300px;
}

.note-editor {
  width: 100%;
  height: 100%;
  padding: 16px;
  border: none;
  font-family: inherit;
  font-size: 14px;
  line-height: 1.6;
  color: #334155;
  box-sizing: border-box;
  outline: none;
  min-height: 200px;
}

.note-editor:focus {
  outline: none;
}

.note-editor::placeholder {
  color: #94a3b8;
}

.note-editor:empty:before {
  content: attr(placeholder);
  color: #94a3b8;
  pointer-events: none;
}

/* 富文本样式 */
.note-editor b,
.note-editor strong {
  font-weight: 700;
}

.note-editor i,
.note-editor em {
  font-style: italic;
}

.note-editor u {
  text-decoration: underline;
}

.note-editor ul {
  list-style-type: disc;
  padding-left: 24px;
  margin: 8px 0;
}

.note-editor li {
  margin: 4px 0;
}

.note-editor blockquote {
  border-left: 3px solid #8b5cf6;
  padding-left: 12px;
  margin: 8px 0;
  color: #64748b;
  font-style: italic;
}

.note-editor h2 {
  font-size: 18px;
  font-weight: 600;
  color: #1e293b;
  margin: 12px 0 8px 0;
}

.note-editor mark {
  background-color: #fef08a;
  color: inherit;
}

.char-count {
  font-size: 12px;
  color: #94a3b8;
}

/* 头部 */
.analysis-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px 20px;
  background: white;
  border-bottom: 1px solid #e2e8f0;
}

.header-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.back-btn {
  padding: 4px;
  background: none;
  border: none;
  font-size: 20px;
  color: #334155;
  cursor: pointer;
  transition: color 0.2s ease;
}

.back-btn:hover {
  color: #64748b;
}

.course-subtitle {
  font-size: 14px;
  color: #94a3b8;
  margin-top: 4px;
}

.course-name {
  font-size: 16px;
  font-weight: 600;
  color: #0f172a;
}

/* 主内容区域 */
.analysis-content {
  display: flex;
  height: calc(100vh - 64px);
}

/* 左侧资源面板 */
.resource-panel {
  width: 260px;
  background: #ffffff;
  border-right: 1px solid #e2e8f0;
  padding: 16px;
  display: flex;
  flex-direction: column;
}

.panel-header {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 12px;
}

.panel-title-icon {
  font-size: 16px;
}

.panel-title {
  font-size: 14px;
  font-weight: 600;
  color: #0f172a;
}

.resource-info {
  margin-bottom: 16px;
}

.resource-count {
  font-size: 12px;
  color: #64748b;
}

/* 资源树 */
.resource-tree {
  margin-bottom: 8px;
}

.tree-item {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 6px 8px;
  border-radius: 6px;
  cursor: pointer;
  transition: background 0.2s ease;
}

.tree-item:hover {
  background: #f8fafc;
}

.tree-item.expandable {
  gap: 4px;
}

.tree-item.resource-item {
  padding-left: 24px;
}

.resource-items {
  margin-left: 16px;
}

.expand-btn {
  background: none;
  border: none;
  padding: 2px;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
}

.expand-icon {
  font-size: 8px;
  color: #64748b;
  transition: transform 0.2s ease;
}

.expand-icon.rotated {
  transform: rotate(-90deg);
}

.tree-icon {
  font-size: 12px;
}

.tree-label {
  flex: 1;
  font-size: 13px;
  color: #334155;
}

.tree-badge {
  font-size: 11px;
  color: #64748b;
  background: #f1f5f9;
  padding: 2px 8px;
  border-radius: 10px;
}

.tree-children {
  padding-left: 20px;
  margin-top: 4px;
}

.tree-children.empty-tree {
  padding: 12px 16px;
  background: #f8fafc;
  border-radius: 8px;
  margin-left: 4px;
}

.tree-children.empty-tree p {
  margin: 0;
  font-size: 12px;
  color: #94a3b8;
  text-align: center;
}

.file-item {
  padding: 6px 8px;
}

.file-icon {
  font-size: 12px;
}

.file-name {
  flex: 1;
  font-size: 12px;
  color: #334155;
}

.file-type {
  font-size: 10px;
  color: #94a3b8;
  background: #e2e8f0;
  padding: 2px 6px;
  border-radius: 4px;
}

.add-note-btn {
  width: 20px;
  height: 20px;
  background: #8b5cf6;
  color: white;
  border: none;
  border-radius: 4px;
  font-size: 12px;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
}

.resource-actions {
  margin-top: auto;
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding-top: 16px;
  border-top: 1px solid #f1f5f9;
}

.resource-btn {
  padding: 10px 12px;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  font-size: 13px;
  font-weight: 500;
  color: #334155;
  cursor: pointer;
  transition: all 0.2s ease;
  background: white;
}

.resource-btn:hover {
  background: #f8fafc;
}

.resource-btn.primary {
  background: #8b5cf6;
  border-color: #8b5cf6;
  color: white;
}

.resource-btn.primary:hover {
  background: #7c3aed;
}

.resource-btn.outline {
  background: white;
  border-color: #cbd5e1;
}

/* 中间内容区域 */
.content-panel {
  flex: 1;
  display: flex;
  flex-direction: column;
  background: #ffffff;
  padding: 20px;
}

.summary-btn {
  align-self: flex-end;
  padding: 10px 20px;
  background: #8b5cf6;
  color: white;
  border: none;
  border-radius: 10px;
  font-size: 14px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.2s ease;
  margin-bottom: 20px;
}

.summary-btn:hover {
  background: #7c3aed;
  transform: translateY(-1px);
}

.chat-area {
  flex: 1;
  overflow-y: auto;
  margin-bottom: 16px;
}

.empty-chat {
  display: flex;
  align-items: center;
  justify-content: center;
  height: 100%;
}

.empty-chat p {
  font-size: 14px;
  color: #94a3b8;
}

.clear-chat-btn {
  align-self: center;
  padding: 6px 14px;
  background: none;
  border: 1px solid #e2e8f0;
  border-radius: 6px;
  font-size: 12px;
  color: #64748b;
  cursor: pointer;
  transition: all 0.2s ease;
  margin-bottom: 12px;
}

.clear-chat-btn:hover {
  background: #f8fafc;
}

.chat-input-container {
  display: flex;
  align-items: center;
  padding: 4px;
  border: 2px solid #a78bfa;
  border-radius: 20px;
  background: white;
}

.chat-input {
  flex: 1;
  padding: 12px 16px;
  border: none;
  border-radius: 18px;
  font-size: 14px;
  background: transparent;
  outline: none;
}

.send-btn {
  width: 36px;
  height: 36px;
  background: #8b5cf6;
  color: white;
  border: none;
  border-radius: 50%;
  font-size: 14px;
  cursor: pointer;
  transition: all 0.2s ease;
  display: flex;
  align-items: center;
  justify-content: center;
}

.send-btn:hover {
  background: #7c3aed;
}

.chat-hint {
  font-size: 11px;
  color: #94a3b8;
  text-align: center;
  margin: 0;
}

/* 右侧AI面板 */
.analysis-content .ai-panel {
  width: 260px !important;
  background: #f8fafc !important;
  border-left: 1px solid #e2e8f0 !important;
  padding: 14px !important;
  display: flex !important;
  flex-direction: column !important;
  min-height: calc(100vh - 64px) !important;
  position: static !important;
  top: auto !important;
  right: auto !important;
  box-shadow: none !important;
  z-index: auto !important;
  border-radius: 0 !important;
}

.ai-panel .panel-title {
  display: none;
}

.ai-title {
  font-size: 16px;
  font-weight: 600;
  color: #1e293b;
  margin-bottom: 14px;
}

.ai-tools {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 6px;
  margin-bottom: 14px;
}

.ai-tool-btn {
  padding: 14px 6px;
  background: #ffffff;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  font-size: 12px;
  font-weight: 500;
  color: #475569;
  cursor: pointer;
  transition: all 0.2s ease;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 5px;
}

.ai-tool-btn:hover:not(.disabled) {
  border-color: #8b5cf6;
  color: #8b5cf6;
  background: #f5f3ff;
}

.ai-tool-btn.drag-over {
  border-color: #8b5cf6;
  background: #ede9fe;
  box-shadow: 0 0 0 2px rgba(139, 92, 246, 0.2);
}

.ai-tool-btn.disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.ai-divider {
  height: 1px;
  background: #e2e8f0;
  margin: 8px 0 16px 0;
}

.saved-section {
  background: transparent;
  padding: 0;
}

.saved-checkbox {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 12px;
  font-weight: 500;
  color: #475569;
  cursor: pointer;
  margin-bottom: 12px;
}

.empty-saved {
  background: #ffffff;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 18px 14px;
  text-align: center;
}

.empty-saved p {
  margin: 0;
  font-size: 11px;
  color: #94a3b8;
  line-height: 1.5;
}

.empty-saved p:first-child {
  font-weight: 500;
  color: #64748b;
  margin-bottom: 3px;
}
</style>
