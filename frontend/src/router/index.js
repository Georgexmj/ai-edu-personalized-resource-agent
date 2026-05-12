import { createRouter, createWebHistory } from 'vue-router'
import Dashboard from '../views/Dashboard.vue'
import Analysis from '../components/Analysis.vue'

const routes = [
  {
    path: '/',
    name: 'Dashboard',
    component: Dashboard
  },
  {
    path: '/analysis/:courseId',
    name: 'Analysis',
    component: Analysis,
    props: true
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

export default router