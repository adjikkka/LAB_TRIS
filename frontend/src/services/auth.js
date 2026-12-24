import { ref } from 'vue'
import { loginRequest } from '../api/auth.js'

const TOKEN_KEY = 'auth_token'
const USER_KEY = 'auth_user'
export const currentUser = ref(readUser())

function readUser() {
  const raw = localStorage.getItem(USER_KEY)
  if (!raw) return null
  try { return JSON.parse(raw) } catch { return null }
}

export function getToken() { return localStorage.getItem(TOKEN_KEY) }

export function clearSession() {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(USER_KEY)
  currentUser.value = null
}

// Синхронизация при истечении JWT и при выходе в другой вкладке.
if (typeof window !== 'undefined') {
  window.addEventListener('auth:expired', clearSession)
  window.addEventListener('storage', (event) => {
    if (event.key === TOKEN_KEY || event.key === USER_KEY) {
      currentUser.value = readUser()
    }
  })
}
export function getCurrentUser() { return currentUser.value }

export async function loginUser(login, password) {
  const session = await loginRequest(login, password)
  localStorage.setItem(TOKEN_KEY, session.token)
  localStorage.setItem(USER_KEY, JSON.stringify(session.user))
  currentUser.value = session.user
  return session.user
}

export function logout() {
  clearSession()
}
