import { createRouter, createWebHistory } from 'vue-router'
import TicketList from './pages/TicketList.vue'
import TicketNew from './pages/TicketNew.vue'
import Login from './pages/Login.vue'
import { getCurrentUser } from './services/auth.js'

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', name: 'ticket-list', component: TicketList },
    { path: '/new', name: 'ticket-new', component: TicketNew, meta: { commandantOnly: true } },
    { path: '/login', name: 'login', component: Login }
  ]
})

router.beforeEach((to) => {
  const user = getCurrentUser()
  if (to.meta.commandantOnly && user?.role !== 'Комендант') return '/'
  if (to.name !== 'login' && !user) return '/login'
})
