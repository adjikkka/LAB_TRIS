<script setup>
import { ref, computed } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { loginUser, getCurrentUser, logout } from '../services/auth.js'
const router = useRouter()
const route = useRoute()
const user = computed(() => getCurrentUser())
const form = ref({ login: '', password: '' })
const error = ref(route.query.expired ? 'Сессия истекла. Войдите снова.' : '')
const isSubmitting = ref(false)
async function onSubmit() {
  error.value = ''
  if (isSubmitting.value) return
  isSubmitting.value = true
  try { await loginUser(form.value.login.trim(), form.value.password); router.push('/') }
  catch (e) { error.value = e.status === 401 ? 'Неверный логин или пароль' : e.message || 'Не удалось выполнить вход' }
  finally { isSubmitting.value = false }
}
function onLogout() { logout() }
</script>

<template>
  <main class="login-page">
    <section class="login-intro"><p class="eyebrow">ЕДИНАЯ СИСТЕМА ОБРАЩЕНИЙ</p><h1>Порядок в каждом обращении.</h1><p>Регистрация, распределение и контроль выполнения заявок общежития в одном месте.</p><div class="login-decoration"><span>01</span><span>02</span><span>03</span></div></section>
    <section class="login-panel">
      <p class="eyebrow">ДОБРО ПОЖАЛОВАТЬ</p><h2>Вход в систему</h2><p class="muted">Введите данные своей учётной записи.</p>
      <div v-if="user" class="notice"><p>Вы вошли как {{ user.name }} ({{ user.role }}).</p><button type="button" @click="onLogout">Выйти</button><router-link to="/">Перейти к заявкам</router-link></div>
      <form v-else @submit.prevent="onSubmit">
        <div class="field"><label for="login">Логин</label><input id="login" v-model="form.login" autocomplete="username" placeholder="Ваш логин" required autofocus /></div>
        <div class="field"><label for="password">Пароль</label><input id="password" type="password" v-model="form.password" autocomplete="current-password" placeholder="Ваш пароль" required /></div>
        <p v-if="error" class="field-error form-error" role="alert">{{ error }}</p>
        <button class="login-submit" type="submit" :disabled="isSubmitting">{{ isSubmitting ? 'Входим…' : 'Войти в систему' }}</button>
      </form>
      <p class="login-footnote">Доступ предоставляется сотрудникам общежития.</p>
    </section>
  </main>
</template>
