<template>
  <div class="dashboard">
    <!-- 侧边栏 -->
    <aside class="sidebar">
      <div class="sidebar-header">
        <div class="logo">
          <svg class="logo-svg" viewBox="0 0 64 64" fill="none" xmlns="http://www.w3.org/2000/svg">
            <path d="M32 4L46 18V38L32 52L18 38V18L32 4Z" fill="url(#logoGradient)"/>
            <path d="M32 10V44M18 26L32 38L46 26" stroke="white" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
            <defs>
              <linearGradient id="logoGradient" x1="0%" y1="0%" x2="100%" y2="100%">
                <stop offset="0%" style="stop-color:#8b5cf6"/>
                <stop offset="100%" style="stop-color:#6366f1"/>
              </linearGradient>
            </defs>
          </svg>
          <span class="logo-text">SmartAdapt Lynx AI</span>
        </div>
      </div>
      
      <nav class="sidebar-nav">
        <button 
          v-for="item in navItems" 
          :key="item.id"
          class="nav-item"
          :class="{ active: activeNav === item.id }"
          @click="activeNav = item.id"
        >
          <span class="nav-icon">{{ item.icon }}</span>
          <span class="nav-label">{{ item.label }}</span>
        </button>
      </nav>
      
      <div class="sidebar-footer">
        <button class="nav-item" @click="handleLogout">
          <span class="nav-icon">🚪</span>
          <span class="nav-label">退出登录</span>
        </button>
      </div>
    </aside>
    
    <!-- 主内容区 -->
    <main class="main-content">
      <!-- 顶部导航 -->
      <header class="top-bar">
        <div class="search-box">
          <span class="search-icon">🔍</span>
          <input type="text" placeholder="搜索课程..." v-model="searchQuery" />
        </div>
        
        <div class="user-menu">
          <button class="user-btn" @click="showUserMenu = !showUserMenu">
            <span class="user-avatar">{{ user?.username?.charAt(0) || 'U' }}</span>
            <span class="user-name">{{ user?.username || '用户' }}</span>
            <span class="dropdown-arrow">▼</span>
          </button>
          
          <div v-if="showUserMenu" class="dropdown-menu">
            <button class="dropdown-item" @click="goToAccount">
              <span>👤</span> 账号详情
            </button>
            <button class="dropdown-item logout" @click="handleLogout">
              <span>🚪</span> 退出登录
            </button>
          </div>
        </div>
      </header>
      
      <!-- 仪表盘内容 -->
      <div v-if="activeNav === 'dashboard'" class="content-area">
        <div class="welcome-section">
          <h2 class="welcome-title">欢迎回来, {{ user?.username || '用户' }}</h2>
          <p class="welcome-subtitle">继续你的学习之旅</p>
        </div>
        
        <!-- 进度统计卡片 -->
        <div class="stats-grid">
          <div class="stat-card" @click="activeNav = 'progress'">
            <div class="stat-icon">📚</div>
            <div class="stat-info">
              <span class="stat-value">{{ courses.length }}</span>
              <span class="stat-label">课程总数</span>
            </div>
          </div>
          
          <div class="stat-card" @click="activeNav = 'progress'">
            <div class="stat-icon">✅</div>
            <div class="stat-info">
              <span class="stat-value">{{ completedCourses }}</span>
              <span class="stat-label">已完成</span>
            </div>
          </div>
          
          <div class="stat-card" @click="activeNav = 'progress'">
            <div class="stat-icon">⏱️</div>
            <div class="stat-info">
              <span class="stat-value">{{ totalProgress }}%</span>
              <span class="stat-label">总进度</span>
            </div>
          </div>
        </div>
        
        <!-- 课程卡片区域 -->
        <div class="courses-section">
          <div class="section-header">
            <h3 class="section-title">我的课程</h3>
            <button class="add-course-btn" @click="showCreateModal = true">+ 创建新课程</button>
          </div>
          
          <div class="courses-grid">
            <div 
              v-for="(course, index) in filteredCourses" 
              :key="course.id"
              class="course-card"
              @click="openCourse(course)"
            >
              <div class="course-image" :style="{ backgroundImage: `url(${course.image})` }">
                <div class="course-overlay">
                  <span class="course-modules">{{ course.modules }}个模块</span>
                </div>
              </div>
              <div class="course-info">
                <h4 class="course-title">{{ course.title }}</h4>
                <p class="course-desc">{{ course.description }}</p>
                <div class="course-progress">
                  <div class="progress-bar">
                    <div class="progress-fill" :style="{ width: course.progress + '%' }"></div>
                  </div>
                  <span class="progress-text">{{ course.progress }}%</span>
                </div>
              </div>
              <button class="delete-btn" @click.stop="deleteCourse(course.id)">×</button>
            </div>
          </div>
        </div>
      </div>
      
      <!-- 学习计划内容 -->
      <div v-if="activeNav === 'plan'" class="content-area">
        <div class="section-header">
          <h3 class="section-title">学习计划</h3>
          <button class="add-course-btn primary" @click="showPlanModal = true">📅 生成新计划</button>
        </div>
        
        <div v-if="plans.length === 0" class="empty-state">
          <div class="empty-icon">📋</div>
          <h4>暂无学习计划</h4>
          <p>点击"生成新计划"开始创建你的学习旅程</p>
        </div>
        
        <div v-else class="plans-list">
          <div v-for="plan in plans" :key="plan.id" class="plan-card">
            <div class="plan-header">
              <h4>{{ plan.title }}</h4>
              <span class="plan-status">{{ plan.status }}</span>
              <button class="delete-btn" @click.stop="deletePlan(plan.id)">×</button>
            </div>
            <p class="plan-desc">{{ plan.description }}</p>
            <div class="plan-progress">
              <div class="progress-bar">
                <div class="progress-fill" :style="{ width: plan.progress + '%' }"></div>
              </div>
              <span class="progress-text">{{ plan.progress }}%</span>
            </div>
          </div>
        </div>
      </div>
      
      <!-- 进度页面 -->
      <div v-if="activeNav === 'progress'" class="content-area progress-page">
        <div class="progress-header-section">
          <h2 class="progress-title">学习进展</h2>
          <p class="progress-subtitle">记录你的数据、成就和学习习惯。</p>
        </div>
        
        <!-- 提示卡片 -->
        <div class="progress-tip-card">
          <div class="tip-icon">💡</div>
          <div class="tip-content">
            <p class="tip-title">准备好开始追踪你的进展了吗？</p>
            <p class="tip-desc">创建学习计划并完成任务，你的成绩、经验值和学习时间将会随着学习自动更新。</p>
          </div>
          <button class="tip-action" @click="activeNav = 'plan'">前往学习计划 →</button>
        </div>
        
        <!-- 统计卡片 -->
        <div class="progress-stats-grid">
          <div class="stat-card">
            <div class="stat-icon">🔥</div>
            <div class="stat-info">
              <span class="stat-value">{{ streakDays }}天</span>
              <span class="stat-label">当前连胜纪录</span>
              <span class="stat-sub">个人最佳: {{ bestStreak }}天</span>
            </div>
          </div>
          
          <div class="stat-card">
            <div class="stat-icon">⏱️</div>
            <div class="stat-info">
              <span class="stat-value">{{ totalStudyTime }}</span>
              <span class="stat-label">总学习时间</span>
              <span class="stat-sub">本周学习{{ weeklyStudyTime }}</span>
            </div>
          </div>
          
          <div class="stat-card">
            <div class="stat-icon">✅</div>
            <div class="stat-info">
              <span class="stat-value">{{ completedTasks }}</span>
              <span class="stat-label">完成任务</span>
              <span class="stat-sub">完成率{{ taskCompletionRate }}%</span>
            </div>
          </div>
          
          <div class="stat-card">
            <div class="stat-icon">⭐</div>
            <div class="stat-info">
              <span class="stat-value">{{ totalExp }}</span>
              <span class="stat-label">总经验值</span>
              <span class="stat-sub">差{{ expToNextLevel }}升级</span>
            </div>
          </div>
        </div>
        
        <!-- 课程精通和每周活动 -->
        <div class="progress-content-grid">
          <div class="course-mastery-card">
            <h4 class="card-title">课程精通</h4>
            <p class="card-subtitle">你在活跃主题上的进展</p>
            
            <div class="mastery-list">
              <div v-for="(mastery, index) in courseMastery" :key="index" class="mastery-item">
                <span class="mastery-course">{{ mastery.course }}</span>
                <div class="mastery-bar-container">
                  <div class="mastery-bar">
                    <div class="mastery-fill" :style="{ width: mastery.progress + '%' }"></div>
                  </div>
                  <span class="mastery-percent">{{ mastery.progress }}%</span>
                </div>
              </div>
            </div>
          </div>
          
          <div class="weekly-activity-card">
            <h4 class="card-title">每周活动</h4>
            <p class="card-subtitle">过去7天学习时间</p>
            
            <div class="activity-chart">
              <div 
                v-for="(day, index) in weeklyActivity" 
                :key="index" 
                class="activity-bar-wrapper"
              >
                <div 
                  class="activity-bar" 
                  :style="{ height: day.height + '%' }"
                  :title="day.label + ': ' + day.hours + '小时'"
                ></div>
                <span class="activity-label">{{ day.label }}</span>
              </div>
            </div>
          </div>
        </div>
        
        <!-- 近期成就 -->
        <div class="achievements-section">
          <h4 class="section-title">近期成就</h4>
          <div class="achievements-grid">
            <div v-for="(achievement, index) in achievements" :key="index" class="achievement-card">
              <span class="achievement-icon">{{ achievement.icon }}</span>
              <span class="achievement-name">{{ achievement.name }}</span>
              <span class="achievement-desc">{{ achievement.description }}</span>
            </div>
          </div>
          
          <!-- 进展更新说明 -->
          <div class="progress-update-section">
            <h4 class="update-title">你的进展如何更新</h4>
            <div class="update-grid">
              <div class="update-item">
                <span class="update-icon">✅</span>
                <div class="update-content">
                  <span class="update-name">完成任务</span>
                  <span class="update-desc">在学习计划中勾选任务，赚取经验并建立连胜纪录</span>
                </div>
              </div>
              <div class="update-item">
                <span class="update-icon">🔥</span>
                <div class="update-content">
                  <span class="update-name">连胜连胜</span>
                  <span class="update-desc">每天至少完成一项任务，以保持连胜纪录并打破纪录</span>
                </div>
              </div>
              <div class="update-item">
                <span class="update-icon">⬆️</span>
                <div class="update-content">
                  <span class="update-name">升级</span>
                  <span class="update-desc">每项任务获得10点经验值，学习计划获得15点经验值，随着学习解锁成就</span>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
      
      <!-- 用途页面 -->
      <div v-if="activeNav === 'usage'" class="content-area">
        <h3 class="section-title">使用统计</h3>
        <div class="usage-grid">
          <div class="usage-card">
            <div class="usage-icon">📊</div>
            <div class="usage-info">
              <span class="usage-value">{{ courses.length }}</span>
              <span class="usage-label">总课程数</span>
            </div>
          </div>
          <div class="usage-card">
            <div class="usage-icon">💬</div>
            <div class="usage-info">
              <span class="usage-value">{{ chatCount }}</span>
              <span class="usage-label">AI对话次数</span>
            </div>
          </div>
          <div class="usage-card">
            <div class="usage-icon">⏰</div>
            <div class="usage-info">
              <span class="usage-value">{{ studyHours }}</span>
              <span class="usage-label">学习时长(小时)</span>
            </div>
          </div>
        </div>
      </div>
      
      <!-- 账号详情页面 -->
      <div v-if="activeNav === 'account'" class="content-area">
        <h3 class="section-title">账号详情</h3>
        <div class="account-card">
          <div class="account-avatar">
            {{ user?.username?.charAt(0) || 'U' }}
          </div>
          <div class="account-info">
            <div class="info-row">
              <span class="info-label">用户名</span>
              <span class="info-value">{{ user?.username }}</span>
            </div>
            <div class="info-row">
              <span class="info-label">电子邮箱</span>
              <span class="info-value">{{ user?.email }}</span>
            </div>
          </div>
          <button class="delete-account-btn" @click="handleDeleteAccount">删除账户</button>
        </div>
      </div>
    </main>
    
    <!-- 创建课程弹窗 -->
    <div v-if="showCreateModal" class="modal-overlay" @click.self="showCreateModal = false">
      <div class="modal-content">
        <div class="modal-header">
          <h3>创建新课程</h3>
          <button class="modal-close" @click="showCreateModal = false">×</button>
        </div>
        <div class="modal-body">
          <p class="modal-hint">在仪表盘中添加一个新主题。你可以以后上传材料。</p>
          <label class="form-label">课程名称</label>
          <input 
            v-model="newCourseName" 
            type="text" 
            class="form-input"
            placeholder="例如：量子计算101"
            @keyup.enter="createCourse"
          />
          <label class="form-label">描述</label>
          <textarea 
            v-model="newCourseDesc" 
            class="form-textarea"
            placeholder="本课程内容的简要概述……"
            rows="4"
          ></textarea>
        </div>
        <div class="modal-footer">
          <button class="btn-cancel" @click="showCreateModal = false">取消</button>
          <button class="btn-primary" @click="createCourse">创建课程</button>
        </div>
      </div>
    </div>
    
    <!-- 学习计划弹窗 -->
    <div v-if="showPlanModal" class="modal-overlay" @click.self="showPlanModal = false">
      <div class="modal-content plan-modal">
        <div class="modal-header">
          <h3>制定学习计划</h3>
          <button class="modal-close" @click="showPlanModal = false">×</button>
        </div>
        <div class="modal-body plan-body">
          <p class="plan-hint">告诉AI你的目标和时间限制。</p>
          
          <label class="form-label">主要目标</label>
          <textarea 
            v-model="planForm.mainGoal" 
            class="form-textarea"
            placeholder="例如：准备计算机网络或者量子计算的期末考试……"
            rows="3"
          ></textarea>
          
          <label class="form-label">精选科目</label>
          <div class="course-checkboxes">
            <label 
              v-for="course in availableCourses" 
              :key="course" 
              class="checkbox-label"
            >
              <input 
                type="checkbox" 
                :checked="planForm.selectedCourses.includes(course)"
                @change="toggleCourse(course)"
              />
              <span>{{ course }}</span>
            </label>
          </div>
          
          <div class="plan-row">
            <div class="plan-column">
              <label class="form-label">每日学习时间</label>
              <select v-model="planForm.dailyHours" class="form-select">
                <option value="1小时">1小时</option>
                <option value="2小时">2小时</option>
                <option value="3小时">3小时</option>
                <option value="4小时">4小时</option>
                <option value="5小时">5小时</option>
              </select>
            </div>
            <div class="plan-column">
              <label class="form-label">目标日期</label>
              <input 
                v-model="planForm.targetDate" 
                type="date" 
                class="form-input"
              />
            </div>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-cancel" @click="showPlanModal = false">取消</button>
          <button class="btn-primary" @click="generatePlan">生成课程</button>
        </div>
      </div>
    </div>
    
    <!-- 添加资源弹窗 -->
    <div v-if="showAddResourceModal" class="modal-overlay" @click.self="closeAddResourceModal">
      <div class="modal-content resource-modal">
        <div class="modal-header">
          <h3>添加资源</h3>
          <button class="modal-close" @click="closeAddResourceModal">×</button>
        </div>
        <div class="modal-body">
          <p class="resource-hint">从你的电脑上传资料，或添加链接。</p>
          
          <div class="resource-tabs">
            <button 
              class="resource-tab"
              :class="{ active: resourceType === 'file' }"
              @click="resourceType = 'file'"
            >
              📁 上传文件
            </button>
            <button 
              class="resource-tab"
              :class="{ active: resourceType === 'text' }"
              @click="resourceType = 'text'"
            >
              📝 输入正文
            </button>
            <button 
              class="resource-tab"
              :class="{ active: resourceType === 'link' }"
              @click="resourceType = 'link'"
            >
              🔗 添加链接
            </button>
          </div>
          
          <div v-if="resourceType === 'file'" class="file-upload-area">
            <div class="upload-box">
              <div class="upload-icon">📤</div>
              <p class="upload-text">拖拽文件到此处，或点击选择文件</p>
              <p class="upload-hint">支持 PDF, DOC, TXT 等格式</p>
              <input 
                type="file" 
                class="file-input" 
                @change="handleFileUpload"
              />
            </div>
          </div>
          
          <div v-if="resourceType === 'text'" class="text-content-area">
            <textarea 
              v-model="resourceForm.content" 
              class="form-textarea"
              placeholder="在此输入内容..."
              rows="8"
            ></textarea>
          </div>
          
          <div v-if="resourceType === 'link'" class="link-area">
            <input 
              v-model="resourceForm.url" 
              type="url" 
              class="form-input"
              placeholder="https://example.com"
            />
            <p class="link-hint">请输入有效的网址</p>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-cancel" @click="closeAddResourceModal">取消</button>
          <button class="btn-primary" @click="addResource">添加</button>
        </div>
      </div>
    </div>
    
    <!-- Toast提示 -->
    <transition name="toast">
      <div v-if="toast.show" class="toast" :class="toast.type">
        <span>{{ toast.icon }}</span>
        <span>{{ toast.message }}</span>
      </div>
    </transition>
  </div>
</template>

<script setup>
import { ref, computed, reactive } from 'vue'
import { useRouter } from 'vue-router'

const router = useRouter()

const emit = defineEmits(['logout', 'deleteAccount'])

const user = ref((() => { try { return JSON.parse(localStorage.getItem('currentUser') || 'null'); } catch { return null; } })())

const activeNav = ref('dashboard')
const showUserMenu = ref(false)
const showCreateModal = ref(false)
const showPlanModal = ref(false)
const showAddResourceModal = ref(false)

const newCourseName = ref('')
const newCourseDesc = ref('')
const searchQuery = ref('')
const chatCount = ref(0)
const studyHours = ref(0)

const resourceType = ref('file')
const resourceForm = reactive({
  title: '',
  category: '主目录',
  content: '',
  url: '',
  file: null
})

const planForm = reactive({
  mainGoal: '',
  selectedCourses: [],
  dailyHours: '2小时',
  targetDate: ''
})

const toast = reactive({
  show: false,
  message: '',
  type: 'success',
  icon: ''
})

const courses = ref(JSON.parse(localStorage.getItem('courses') || '[]'))
const plans = ref(JSON.parse(localStorage.getItem('plans') || '[]'))

const navItems = [
  { id: 'dashboard', icon: '📊', label: '仪表盘' },
  { id: 'plan', icon: '📅', label: '学习计划' },
  { id: 'progress', icon: '📈', label: '进度' },
  { id: 'usage', icon: '📋', label: '用途' },
]

const courseImages = [
  'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?w=400&h=200&fit=crop',
  'https://images.unsplash.com/photo-1501504905252-473c47e087f8?w=400&h=200&fit=crop',
  'https://images.unsplash.com/photo-1434030216411-0b793f4b4173?w=400&h=200&fit=crop',
  'https://images.unsplash.com/photo-1488190211105-8b0e65b80b4e?w=400&h=200&fit=crop',
  'https://images.unsplash.com/photo-1456513080510-7bf3a84b82f8?w=400&h=200&fit=crop',
  'https://images.unsplash.com/photo-1546410531-bb4caa6b424d?w=400&h=200&fit=crop',
]

const filteredCourses = computed(() => {
  if (!searchQuery.value) return courses.value
  return courses.value.filter(c => 
    c.title.toLowerCase().includes(searchQuery.value.toLowerCase())
  )
})

const completedCourses = computed(() => {
  return courses.value.filter(c => c.progress === 100).length
})

const totalProgress = computed(() => {
  if (courses.value.length === 0) return 0
  const sum = courses.value.reduce((acc, c) => acc + c.progress, 0)
  return Math.round(sum / courses.value.length)
})

const availableCourses = computed(() => {
  return courses.value.map(c => c.title)
})

// 学习进展数据
const streakDays = ref(0)
const bestStreak = ref(0)
const totalStudyTime = ref('0小时')
const weeklyStudyTime = ref('0小时')
const completedTasks = ref(0)
const taskCompletionRate = ref(0)
const totalExp = ref(0)
const expToNextLevel = ref(100)

const courseMastery = ref([
  { course: '计算机网络', progress: 0 }
])

const weeklyActivity = ref([
  { label: 'M', hours: 0, height: 0 },
  { label: 'T', hours: 0, height: 0 },
  { label: 'W', hours: 0, height: 0 },
  { label: 'T', hours: 0, height: 0 },
  { label: 'F', hours: 0, height: 0 },
  { label: 'S', hours: 0, height: 0 },
  { label: 'S', hours: 0, height: 0 }
])

const achievements = ref([
  { icon: '🐦', name: '早鸟', description: '上午9点前完成5项任务' },
  { icon: '📈', name: '一帆风顺', description: '连续三天学习' },
  { icon: '🎯', name: '测验主持人', description: '3个测验拿100分' }
])

function showToast(message, type = 'success', icon = '✅') {
  toast.message = message
  toast.type = type
  toast.icon = icon
  toast.show = true
  setTimeout(() => {
    toast.show = false
  }, 3000)
}

function goToAccount() {
  showUserMenu.value = false
  activeNav.value = 'account'
}

function handleLogout() {
  localStorage.removeItem('currentUser')
  emit('logout')
}

function deletePlan(planId) {
  if (confirm('确定要删除这个学习计划吗？此操作不可撤销。')) {
    plans.value = plans.value.filter(p => p.id !== planId)
    localStorage.setItem('plans', JSON.stringify(plans.value))
    showToast('学习计划已删除', 'success', '✅')
  }
}

function handleDeleteAccount() {
  if (confirm('确定要删除账户吗？此操作不可撤销。')) {
    const users = JSON.parse(localStorage.getItem('registeredUsers') || '[]')
    const filtered = users.filter(u => u.email !== user.value?.email)
    localStorage.setItem('registeredUsers', JSON.stringify(filtered))
    localStorage.removeItem('currentUser')
    localStorage.removeItem('courses')
    localStorage.removeItem('plans')
    emit('deleteAccount')
  }
}

function createCourse() {
  if (!newCourseName.value.trim()) {
    showToast('请输入课程名称', 'error', '❌')
    return
  }
  
  const randomImage = courseImages[Math.floor(Math.random() * courseImages.length)]
  const newCourse = {
    id: Date.now(),
    title: newCourseName.value,
    description: newCourseDesc.value || '暂无描述',
    progress: 0,
    modules: Math.floor(Math.random() * 10) + 1,
    completedModules: 0,
    image: randomImage
  }
  
  courses.value.push(newCourse)
  localStorage.setItem('courses', JSON.stringify(courses.value))
  
  newCourseName.value = ''
  newCourseDesc.value = ''
  showCreateModal.value = false
  showToast('课程创建成功！', 'success', '✅')
}

function deleteCourse(courseId) {
  courses.value = courses.value.filter(c => c.id !== courseId)
  localStorage.setItem('courses', JSON.stringify(courses.value))
  showToast('课程已删除', 'success', '✅')
}

function openCourse(course) {
  router.push({ name: 'Analysis', params: { courseId: course.id } })
}

function toggleCourse(course) {
  const index = planForm.selectedCourses.indexOf(course)
  if (index > -1) {
    planForm.selectedCourses.splice(index, 1)
  } else {
    planForm.selectedCourses.push(course)
  }
}

function generatePlan() {
  if (!planForm.mainGoal.trim()) {
    showToast('请输入主要目标', 'error', '❌')
    return
  }
  
  const newPlan = {
    id: Date.now(),
    title: planForm.mainGoal,
    description: `每日学习${planForm.dailyHours}，目标日期：${planForm.targetDate || '未设置'}`,
    status: '进行中',
    progress: 0,
    courses: [...planForm.selectedCourses]
  }
  
  plans.value.push(newPlan)
  localStorage.setItem('plans', JSON.stringify(plans.value))
  
  planForm.mainGoal = ''
  planForm.selectedCourses = []
  planForm.dailyHours = '2小时'
  planForm.targetDate = ''
  showPlanModal.value = false
  showToast('学习计划已生成！', 'success', '✅')
}

function openAddResourceModal() {
  showAddResourceModal.value = true
  resourceType.value = 'file'
  resourceForm.title = ''
  resourceForm.category = '主目录'
  resourceForm.content = ''
  resourceForm.url = ''
  resourceForm.file = null
}

function closeAddResourceModal() {
  showAddResourceModal.value = false
}

function addResource() {
  if (!resourceForm.title.trim()) {
    showToast('请输入标题', 'error', '❌')
    return
  }
  
  showToast('资源添加成功！', 'success', '✅')
  closeAddResourceModal()
}

function handleFileUpload(event) {
  const file = event.target.files[0]
  if (file) {
    resourceForm.file = file
    resourceForm.title = file.name
  }
}
</script>

<style scoped>
.dashboard {
  display: flex;
  min-height: 100vh;
  background: #f8fafc;
}

.sidebar {
  width: 260px;
  background: white;
  border-right: 1px solid #e2e8f0;
  display: flex;
  flex-direction: column;
}

.sidebar-header {
  padding: 20px;
  border-bottom: 1px solid #f1f5f9;
}

.logo {
  display: flex;
  align-items: center;
  gap: 12px;
}

.logo-svg {
  width: 56px;
  height: 56px;
}

.logo-text {
  font-size: 18px;
  font-weight: 700;
  color: #8b5cf6;
}

.sidebar-nav {
  flex: 1;
  padding: 16px 12px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.nav-item {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 16px;
  background: none;
  border: none;
  border-radius: 10px;
  font-size: 14px;
  font-weight: 500;
  color: #64748b;
  cursor: pointer;
  transition: all 0.2s ease;
  width: 100%;
  text-align: left;
}

.nav-item:hover {
  background: #f8fafc;
  color: #334155;
}

.nav-item.active {
  background: #f5f3ff;
  color: #7c3aed;
}

.nav-icon {
  font-size: 18px;
}

.sidebar-footer {
  padding: 16px 12px;
  border-top: 1px solid #f1f5f9;
}

.main-content {
  flex: 1;
  display: flex;
  flex-direction: column;
}

.top-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px 24px;
  background: white;
  border-bottom: 1px solid #e2e8f0;
}

.search-box {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 10px 16px;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  width: 320px;
}

.search-icon {
  font-size: 16px;
}

.search-box input {
  flex: 1;
  border: none;
  background: none;
  font-size: 14px;
  outline: none;
}

.user-menu {
  position: relative;
}

.user-btn {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 8px 14px;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  cursor: pointer;
  transition: all 0.2s ease;
}

.user-btn:hover {
  background: #f1f5f9;
}

.user-avatar {
  width: 32px;
  height: 32px;
  background: linear-gradient(135deg, #6366f1 0%, #8b5cf6 100%);
  border-radius: 8px;
  display: flex;
  align-items: center;
  justify-content: center;
  color: white;
  font-size: 14px;
  font-weight: 600;
}

.user-name {
  font-size: 14px;
  font-weight: 500;
  color: #334155;
}

.dropdown-arrow {
  font-size: 10px;
  color: #94a3b8;
}

.dropdown-menu {
  position: absolute;
  top: calc(100% + 8px);
  right: 0;
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 8px;
  min-width: 180px;
  box-shadow: 0 10px 40px rgba(0, 0, 0, 0.1);
  z-index: 100;
}

.dropdown-item {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 10px 14px;
  background: none;
  border: none;
  border-radius: 8px;
  font-size: 14px;
  color: #334155;
  cursor: pointer;
  width: 100%;
  text-align: left;
  transition: all 0.2s ease;
}

.dropdown-item:hover {
  background: #f8fafc;
}

.dropdown-item.logout {
  color: #ef4444;
}

.content-area {
  flex: 1;
  padding: 24px;
  overflow-y: auto;
}

.welcome-section {
  margin-bottom: 24px;
}

.welcome-title {
  font-size: 24px;
  font-weight: 700;
  color: #0f172a;
  margin: 0 0 4px 0;
}

.welcome-subtitle {
  font-size: 14px;
  color: #64748b;
  margin: 0;
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 16px;
  margin-bottom: 32px;
}

.stat-card {
  background: white;
  border-radius: 16px;
  padding: 20px;
  display: flex;
  align-items: center;
  gap: 16px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
  cursor: pointer;
  transition: all 0.3s cubic-bezier(0.4, 0, 0.2, 1);
}

.stat-card:hover {
  box-shadow: 0 8px 24px rgba(0, 0, 0, 0.1);
  transform: translateY(-2px);
}

.stat-icon {
  font-size: 32px;
}

.stat-info {
  display: flex;
  flex-direction: column;
}

.stat-value {
  font-size: 24px;
  font-weight: 700;
  color: #0f172a;
}

.stat-label {
  font-size: 13px;
  color: #64748b;
}

.courses-section {
  margin-top: 24px;
}

.section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 20px;
}

.section-title {
  font-size: 18px;
  font-weight: 600;
  color: #0f172a;
  margin: 0;
}

.add-course-btn {
  padding: 10px 18px;
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  font-size: 14px;
  font-weight: 500;
  color: #334155;
  cursor: pointer;
  transition: all 0.2s ease;
}

.add-course-btn:hover {
  background: #f8fafc;
  border-color: #cbd5e1;
}

.add-course-btn.primary {
  background: #8b5cf6;
  border-color: #8b5cf6;
  color: white;
}

.add-course-btn.primary:hover {
  background: #7c3aed;
}

.courses-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
  gap: 20px;
}

.course-card {
  background: white;
  border-radius: 16px;
  overflow: hidden;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
  cursor: pointer;
  transition: all 0.3s cubic-bezier(0.4, 0, 0.2, 1);
  position: relative;
}

.course-card:hover {
  box-shadow: 0 12px 32px rgba(0, 0, 0, 0.12);
  transform: translateY(-4px) scale(1.02);
}

.course-image {
  height: 140px;
  background-size: cover;
  background-position: center;
  position: relative;
}

.course-overlay {
  position: absolute;
  bottom: 0;
  left: 0;
  right: 0;
  padding: 12px;
  background: linear-gradient(to top, rgba(0,0,0,0.6), transparent);
}

.course-modules {
  font-size: 12px;
  color: white;
  background: rgba(255,255,255,0.2);
  padding: 4px 10px;
  border-radius: 12px;
}

.course-info {
  padding: 16px;
}

.course-title {
  font-size: 16px;
  font-weight: 600;
  color: #0f172a;
  margin: 0 0 6px 0;
}

.course-desc {
  font-size: 13px;
  color: #64748b;
  margin: 0 0 12px 0;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.course-progress {
  display: flex;
  align-items: center;
  gap: 10px;
}

.progress-bar {
  flex: 1;
  height: 6px;
  background: #e2e8f0;
  border-radius: 3px;
  overflow: hidden;
}

.progress-bar.large {
  height: 10px;
}

.progress-fill {
  height: 100%;
  background: linear-gradient(90deg, #6366f1 0%, #8b5cf6 100%);
  border-radius: 3px;
  transition: width 0.3s ease;
}

.progress-text {
  font-size: 12px;
  font-weight: 500;
  color: #64748b;
  min-width: 36px;
}

.delete-btn {
  position: absolute;
  top: 10px;
  right: 10px;
  width: 28px;
  height: 28px;
  background: white;
  border: none;
  border-radius: 50%;
  color: #64748b;
  font-size: 14px;
  font-weight: bold;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  opacity: 0;
  transition: opacity 0.2s ease;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.15);
}

.course-card:hover .delete-btn,
.plan-card:hover .delete-btn {
  opacity: 1;
}

.empty-state {
  text-align: center;
  padding: 60px 20px;
  background: white;
  border-radius: 16px;
}

.empty-icon {
  font-size: 48px;
  margin-bottom: 16px;
}

.empty-state h4 {
  font-size: 18px;
  font-weight: 600;
  color: #0f172a;
  margin: 0 0 8px 0;
}

.empty-state p {
  font-size: 14px;
  color: #64748b;
  margin: 0;
}

.plans-list {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.plan-card {
  background: white;
  border-radius: 12px;
  padding: 20px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
  position: relative;
}

.plan-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 8px;
}

.plan-header h4 {
  font-size: 16px;
  font-weight: 600;
  color: #0f172a;
  margin: 0;
}

.plan-status {
  font-size: 12px;
  color: #10b981;
  background: #dcfce7;
  padding: 4px 10px;
  border-radius: 12px;
}

.plan-desc {
  font-size: 14px;
  color: #64748b;
  margin: 0 0 12px 0;
}

.progress-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
  gap: 16px;
}

.progress-card {
  background: white;
  border-radius: 12px;
  padding: 20px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
}

.progress-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 12px;
}

.progress-header h4 {
  font-size: 15px;
  font-weight: 600;
  color: #0f172a;
  margin: 0;
}

.progress-badge {
  font-size: 14px;
  font-weight: 600;
  color: #8b5cf6;
}

.progress-info {
  font-size: 12px;
  color: #94a3b8;
  margin: 8px 0 0 0;
}

.usage-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 16px;
}

.usage-card {
  background: white;
  border-radius: 16px;
  padding: 24px;
  display: flex;
  align-items: center;
  gap: 16px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
}

.usage-icon {
  font-size: 36px;
}

.usage-info {
  display: flex;
  flex-direction: column;
}

.usage-value {
  font-size: 28px;
  font-weight: 700;
  color: #0f172a;
}

.usage-label {
  font-size: 13px;
  color: #64748b;
}

.account-card {
  background: white;
  border-radius: 16px;
  padding: 32px;
  max-width: 480px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
}

.account-avatar {
  width: 80px;
  height: 80px;
  background: linear-gradient(135deg, #6366f1 0%, #8b5cf6 100%);
  border-radius: 16px;
  display: flex;
  align-items: center;
  justify-content: center;
  color: white;
  font-size: 32px;
  font-weight: 600;
  margin: 0 auto 24px;
}

.account-info {
  margin-bottom: 24px;
}

.info-row {
  display: flex;
  justify-content: space-between;
  padding: 12px 0;
  border-bottom: 1px solid #f1f5f9;
}

.info-label {
  font-size: 14px;
  color: #64748b;
}

.info-value {
  font-size: 14px;
  font-weight: 500;
  color: #0f172a;
}

.delete-account-btn {
  width: 100%;
  padding: 12px;
  background: #fef2f2;
  border: 1px solid #fecaca;
  border-radius: 10px;
  font-size: 14px;
  font-weight: 500;
  color: #ef4444;
  cursor: pointer;
  transition: all 0.2s ease;
}

.delete-account-btn:hover {
  background: #fee2e2;
}

/* 模态框样式 */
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

.modal-content {
  background: white;
  border-radius: 16px;
  width: 420px;
  max-height: 90vh;
  overflow: hidden;
  box-shadow: 0 20px 60px rgba(0, 0, 0, 0.2);
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 20px 24px;
  border-bottom: 1px solid #f1f5f9;
}

.modal-header h3 {
  font-size: 18px;
  font-weight: 600;
  color: #0f172a;
  margin: 0;
}

.modal-close {
  width: 32px;
  height: 32px;
  background: #f8fafc;
  border: none;
  border-radius: 8px;
  font-size: 20px;
  color: #64748b;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
}

.modal-close:hover {
  background: #e2e8f0;
}

.modal-body {
  padding: 24px;
  max-height: 60vh;
  overflow-y: auto;
}

.modal-hint {
  font-size: 14px;
  color: #64748b;
  margin: 0 0 20px 0;
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
  padding: 16px 24px;
  border-top: 1px solid #f1f5f9;
}

.form-label {
  display: block;
  font-size: 13px;
  font-weight: 500;
  color: #334155;
  margin-bottom: 8px;
}

.form-input, .form-textarea, .form-select {
  width: 100%;
  padding: 12px 14px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  font-size: 14px;
  transition: all 0.2s ease;
  margin-bottom: 16px;
  box-sizing: border-box;
}

.form-input:focus, .form-textarea:focus, .form-select:focus {
  outline: none;
  border-color: #8b5cf6;
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.1);
}

.btn-cancel {
  padding: 12px 24px;
  background: white;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  font-size: 14px;
  font-weight: 500;
  color: #475569;
  cursor: pointer;
  transition: all 0.2s ease;
}

.btn-cancel:hover {
  background: #f8fafc;
}

.btn-primary {
  padding: 12px 24px;
  background: #8b5cf6;
  border: none;
  border-radius: 10px;
  font-size: 14px;
  font-weight: 500;
  color: white;
  cursor: pointer;
  transition: all 0.2s ease;
}

.btn-primary:hover {
  background: #7c3aed;
  transform: translateY(-1px);
  box-shadow: 0 4px 12px rgba(99, 102, 241, 0.3);
}

/* 学习计划弹窗样式 */
.plan-modal {
  width: 480px;
}

.plan-hint {
  color: #64748b;
  font-size: 14px;
  margin-bottom: 20px;
}

.course-checkboxes {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  margin-bottom: 20px;
}

.checkbox-label {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 8px 14px;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  cursor: pointer;
  font-size: 14px;
  color: #475569;
  transition: all 0.2s;
}

.checkbox-label:hover {
  background: #f1f5f9;
  border-color: #cbd5e1;
}

.checkbox-label input[type="checkbox"] {
  width: 16px;
  height: 16px;
  accent-color: #8b5cf6;
}

.checkbox-label:has(input:checked) {
  background: #f5f3ff;
  border-color: #8b5cf6;
  color: #7c3aed;
}

.plan-row {
  display: flex;
  gap: 16px;
}

.plan-column {
  flex: 1;
}

/* 添加资源弹窗样式 */
.resource-modal {
  width: 480px;
}

.resource-hint {
  font-size: 13px;
  color: #64748b;
  margin: 0 0 20px 0;
}

.resource-tabs {
  display: flex;
  gap: 8px;
  margin-bottom: 20px;
  padding-bottom: 20px;
  border-bottom: 1px solid #e2e8f0;
}

.resource-tab {
  flex: 1;
  padding: 12px;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  font-size: 14px;
  font-weight: 500;
  color: #64748b;
  cursor: pointer;
  transition: all 0.2s ease;
}

.resource-tab:hover {
  background: #f1f5f9;
  border-color: #cbd5e1;
}

.resource-tab.active {
  background: #8b5cf6;
  border-color: #8b5cf6;
  color: white;
}

.file-upload-area {
  margin-top: 8px;
}

.upload-box {
  position: relative;
  border: 2px dashed #cbd5e1;
  border-radius: 12px;
  padding: 32px;
  text-align: center;
  cursor: pointer;
  transition: all 0.2s ease;
}

.upload-box:hover {
  border-color: #8b5cf6;
  background: #faf5ff;
}

.upload-icon {
  font-size: 32px;
  margin-bottom: 12px;
}

.upload-text {
  margin: 0 0 8px 0;
  font-size: 15px;
  font-weight: 500;
  color: #334155;
}

.upload-hint {
  margin: 0;
  font-size: 13px;
  color: #94a3b8;
}

.file-input {
  position: absolute;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  opacity: 0;
  cursor: pointer;
}

.text-content-area {
  margin-top: 8px;
}

.link-area {
  margin-top: 8px;
}

.link-hint {
  margin: 8px 0 0 0;
  font-size: 12px;
  color: #94a3b8;
}

/* 学习进展页面样式 */
.progress-page {
  padding: 32px 24px;
}

.progress-header-section {
  margin-bottom: 20px;
}

.progress-title {
  font-size: 28px;
  font-weight: 700;
  color: #0f172a;
  margin: 0 0 8px 0;
}

.progress-subtitle {
  font-size: 14px;
  color: #64748b;
  margin: 0;
}

.progress-tip-card {
  display: flex;
  align-items: center;
  gap: 16px;
  padding: 20px 24px;
  background: linear-gradient(135deg, #fef3c7 0%, #fde68a 100%);
  border-radius: 16px;
  margin-bottom: 24px;
}

.tip-icon {
  font-size: 32px;
}

.tip-content {
  flex: 1;
}

.tip-title {
  font-size: 15px;
  font-weight: 600;
  color: #92400e;
  margin: 0 0 4px 0;
}

.tip-desc {
  font-size: 13px;
  color: #b45309;
  margin: 0;
}

.tip-action {
  padding: 10px 18px;
  background: #f59e0b;
  color: white;
  border: none;
  border-radius: 10px;
  font-size: 14px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.2s;
}

.tip-action:hover {
  background: #d97706;
}

.progress-stats-grid {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 16px;
  margin-bottom: 24px;
}

.progress-stats-grid .stat-card {
  background: white;
  border-radius: 16px;
  padding: 20px;
  display: flex;
  flex-direction: column;
  gap: 12px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
}

.progress-stats-grid .stat-icon {
  font-size: 24px;
}

.progress-stats-grid .stat-info {
  display: flex;
  flex-direction: column;
}

.progress-stats-grid .stat-value {
  font-size: 28px;
  font-weight: 700;
  color: #0f172a;
}

.progress-stats-grid .stat-label {
  font-size: 13px;
  color: #64748b;
}

.progress-stats-grid .stat-sub {
  font-size: 12px;
  color: #94a3b8;
}

.progress-content-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 20px;
  margin-bottom: 24px;
}

.course-mastery-card,
.weekly-activity-card {
  background: white;
  border-radius: 16px;
  padding: 24px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
}

.card-title {
  font-size: 16px;
  font-weight: 600;
  color: #0f172a;
  margin: 0 0 4px 0;
}

.card-subtitle {
  font-size: 13px;
  color: #64748b;
  margin: 0 0 20px 0;
}

.mastery-list {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.mastery-item {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.mastery-course {
  font-size: 14px;
  font-weight: 500;
  color: #334155;
}

.mastery-bar-container {
  display: flex;
  align-items: center;
  gap: 12px;
}

.mastery-bar {
  flex: 1;
  height: 8px;
  background: #f1f5f9;
  border-radius: 4px;
  overflow: hidden;
}

.mastery-fill {
  height: 100%;
  background: linear-gradient(90deg, #6366f1 0%, #8b5cf6 100%);
  border-radius: 4px;
  transition: width 0.5s ease;
}

.mastery-percent {
  font-size: 13px;
  font-weight: 600;
  color: #6366f1;
  min-width: 40px;
  text-align: right;
}

.activity-chart {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  height: 120px;
  padding-top: 20px;
}

.activity-bar-wrapper {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 8px;
  flex: 1;
}

.activity-bar {
  width: 32px;
  background: linear-gradient(180deg, #ddd6fe 0%, #c4b5fd 100%);
  border-radius: 8px 8px 0 0;
  min-height: 4px;
  transition: height 0.5s ease;
}

.activity-label {
  font-size: 11px;
  color: #94a3b8;
}

.achievements-section {
  margin-top: 8px;
}

.achievements-section .section-title {
  font-size: 18px;
  font-weight: 600;
  color: #0f172a;
  margin: 0 0 16px 0;
}

.achievements-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 16px;
  margin-bottom: 24px;
}

.achievement-card {
  background: white;
  border-radius: 12px;
  padding: 16px;
  display: flex;
  flex-direction: column;
  gap: 8px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.04);
}

.achievement-icon {
  font-size: 24px;
}

.achievement-name {
  font-size: 14px;
  font-weight: 600;
  color: #0f172a;
}

.achievement-desc {
  font-size: 12px;
  color: #64748b;
}

.progress-update-section {
  background: #f8fafc;
  border-radius: 16px;
  padding: 24px;
}

.update-title {
  font-size: 16px;
  font-weight: 600;
  color: #0f172a;
  margin: 0 0 16px 0;
}

.update-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 20px;
}

.update-item {
  display: flex;
  gap: 12px;
}

.update-icon {
  font-size: 20px;
}

.update-content {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.update-name {
  font-size: 14px;
  font-weight: 500;
  color: #334155;
}

.update-desc {
  font-size: 12px;
  color: #64748b;
  line-height: 1.4;
}

/* Toast提示 */
.toast {
  position: fixed;
  top: 24px;
  left: 50%;
  transform: translateX(-50%);
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 16px 24px;
  border-radius: 12px;
  font-size: 15px;
  font-weight: 500;
  z-index: 2000;
  box-shadow: 0 10px 40px rgba(0, 0, 0, 0.15);
}

.toast.success {
  background: #dcfce7;
  color: #166534;
}

.toast.error {
  background: #fef2f2;
  color: #991b1b;
}

.toast-enter-active, .toast-leave-active {
  transition: all 0.3s ease;
}

.toast-enter-from {
  opacity: 0;
  transform: translateX(-50%) translateY(-20px);
}

.toast-leave-to {
  opacity: 0;
  transform: translateX(-50%) translateY(-20px);
}
</style>
