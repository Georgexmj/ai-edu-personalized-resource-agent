import { createRouter, createWebHistory } from 'vue-router'
import LoginPage from '@/views/LoginPage.vue'
import ChatPage from '@/views/ChatPage.vue'
import ConfigPage from '@/views/ConfigPage.vue'
import ImageBuildPage from '@/views/ImageBuildPage.vue'
import { getConfigStatus } from '@/api'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: '/login',
      name: 'login',
      component: LoginPage,
      meta: { title: 'A3 - 登录' },
    },
    {
      path: '/config',
      name: 'config',
      component: ConfigPage,
      meta: { title: 'A3 - 配置 API Key', requiresAuth: true },
    },
    {
      path: '/',
      name: 'chat',
      component: ChatPage,
      meta: { title: 'A3 学习助手', requiresAuth: true, requiresConfig: true },
    },
    {
      path: '/profile',
      name: 'profile',
      component: ImageBuildPage,
      meta: { title: '学生画像 - A3', requiresAuth: true, requiresConfig: true },
    },
    {
      path: '/:pathMatch(.*)*',
      redirect: '/',
    },
  ],
})

let configChecked = false
router.beforeEach(async (to, _from, next) => {
  // 设置页面标题
  document.title = (to.meta.title as string) || 'A3 学习助手'

  const token = localStorage.getItem('a3_token')
  if (to.meta.requiresAuth && !token) {
    next('/login')
    return
  }

  // 登录后自动检查是否已配置 API Key
  if (to.meta.requiresConfig && !configChecked) {
    try {
      const status = await getConfigStatus()
      configChecked = status.configured
      if (!status.configured) {
        next('/config')
        return
      }
    } catch {
      // 如果 token 失效（后端重启），跳回登录页
      if (!localStorage.getItem('a3_token')) {
        next('/login')
        return
      }
      // 否则放行（可能是网络错误等）
    }
  }

  next()
})

export default router
