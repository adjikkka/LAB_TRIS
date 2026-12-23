<script setup>
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { getCurrentUser, logout } from '../services/auth.js'
const router = useRouter()
const user = computed(() => getCurrentUser())
const isCommandant = computed(() => user.value?.role === 'Комендант')
function onLogout() { logout(); router.push('/login') }
</script>

<template>
  <header class="app-header">
    <router-link to="/" class="brand"><span class="brand-mark">Д</span><span>ДомСервис<small>Обращения общежития</small></span></router-link>
    <nav v-if="user" class="app-nav" aria-label="Основное меню">
      <router-link to="/">{{ isCommandant ? 'Все обращения' : 'Мои заявки' }}</router-link>
      <router-link v-if="isCommandant" to="/new">Создать обращение</router-link>
    </nav>
    <div class="app-user">
      <template v-if="user"><span class="user-label"><b>{{ user.name }}</b><small>{{ user.role }}</small></span><button class="logout-button" type="button" @click="onLogout">Выйти</button></template>
      <router-link v-else to="/login" class="login-link">Войти</router-link>
    </div>
  </header>
</template>
