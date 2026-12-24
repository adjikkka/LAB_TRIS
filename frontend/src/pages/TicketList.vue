<script setup>
import { ref, computed, onMounted } from 'vue'
import { getTickets, updateTicketStatus, deleteTicket } from '../api/tickets.js'
import { getCurrentUser } from '../services/auth.js'

const user = computed(() => getCurrentUser())
const tickets = ref([])
const statusFilter = ref('')
const loading = ref(true)
const error = ref('')
const busyId = ref(null)
const completionText = ref({})
const isCommandant = computed(() => user.value?.role === 'Комендант')
const stats = computed(() => ({
  total: tickets.value.length,
  fresh: tickets.value.filter(t => t.status === 'New').length,
  progress: tickets.value.filter(t => t.status === 'InProgress').length,
  closed: tickets.value.filter(t => t.status === 'Closed').length
}))
const labels = { New: 'Новая', InProgress: 'В работе', Closed: 'Завершена', Cancelled: 'Отменена' }

async function load() {
  loading.value = true
  error.value = ''
  try { tickets.value = await getTickets(statusFilter.value) }
  catch (e) { error.value = e.message || 'Не удалось загрузить обращения' }
  finally { loading.value = false }
}

async function removeTicket(ticket) {
  const confirmed = window.confirm(`Удалить обращение ${ticket.number}? Это действие нельзя отменить.`)
  if (!confirmed) return

  busyId.value = ticket.id
  error.value = ''
  try {
    await deleteTicket(ticket.id)
    await load()
  } catch (e) { error.value = e.message || 'Не удалось удалить обращение' }
  finally { busyId.value = null }
}

async function changeStatus(ticket, status) {
  busyId.value = ticket.id
  error.value = ''
  try {
    await updateTicketStatus(ticket.id, status, completionText.value[ticket.id] || '')
    await load()
  } catch (e) { error.value = e.message }
  finally { busyId.value = null }
}

onMounted(load)
</script>

<template>
  <main class="page">
    <template v-if="!user">
      <h1>Система обработки обращений</h1>
      <p class="notice">Для работы войдите в систему. <router-link to="/login">Перейти ко входу</router-link></p>
    </template>
    <template v-else-if="isCommandant">
      <div class="page-heading">
        <div><p class="eyebrow">ПАНЕЛЬ УПРАВЛЕНИЯ</p><h1>Обращения общежития</h1><p class="muted">Контроль заявок и распределение задач между исполнителями.</p></div>
        <router-link class="primary-link" to="/new">+ Новое обращение</router-link>
      </div>
      <section class="stats-grid">
        <article class="stat-card"><span>Всего заявок</span><strong>{{ stats.total }}</strong></article>
        <article class="stat-card"><span>Новые</span><strong>{{ stats.fresh }}</strong></article>
        <article class="stat-card"><span>В работе</span><strong>{{ stats.progress }}</strong></article>
        <article class="stat-card"><span>Завершённые</span><strong>{{ stats.closed }}</strong></article>
      </section>
      <div class="section-heading"><h2>Все обращения</h2><button class="secondary-button" @click="load">Обновить</button></div>
    </template>
    <template v-else>
      <div class="page-heading">
        <div><p class="eyebrow">РАБОЧЕЕ МЕСТО ИСПОЛНИТЕЛЯ</p><h1>Мои заявки</h1><p class="muted">Здесь отображаются обращения, назначенные вам.</p></div>
        <button class="secondary-button" @click="load">Обновить список</button>
      </div>
    </template>

    <div v-if="user" class="field ticket-filter">
      <label for="status-filter">Фильтр по статусу</label>
      <select id="status-filter" v-model="statusFilter" @change="load">
        <option value="">Все статусы</option>
        <option value="New">Новое</option>
        <option value="InProgress">В работе</option>
        <option value="Closed">Выполнено</option>
        <option value="Cancelled">Отменено</option>
      </select>
    </div>

    <p v-if="loading" class="notice">Загружаем обращения…</p>
    <p v-else-if="error" class="notice notice-error">{{ error }} <button class="secondary-button" @click="load">Повторить</button></p>
    <section v-else-if="user && tickets.length" class="ticket-list">
      <article v-for="ticket in tickets" :key="ticket.id" class="ticket-card">
        <div class="ticket-topline"><span class="ticket-number">{{ ticket.number }}</span><span class="status-pill" :class="'status-' + ticket.status">{{ labels[ticket.status] || ticket.status }}</span></div>
        <h3>{{ ticket.title }}</h3>
        <p class="ticket-description">{{ ticket.description }}</p>
        <div class="ticket-meta"><span>Комната: <b>{{ ticket.roomNumber }}</b></span><span v-if="isCommandant">Исполнитель: <b>{{ ticket.assigneeName || 'Не назначен' }}</b></span><span>Создано: {{ new Date(ticket.createdAt).toLocaleDateString('ru-RU') }}</span></div>
        <div v-if="ticket.completionComment" class="completion-note"><b>Отчёт исполнителя:</b> {{ ticket.completionComment }}</div>
        <div v-if="isCommandant" class="ticket-actions">
          <button class="danger-button" :disabled="busyId === ticket.id" @click="removeTicket(ticket)">Удалить обращение</button>
        </div>
        <div v-if="!isCommandant && ticket.status === 'New'" class="ticket-actions">
          <button :disabled="busyId === ticket.id" @click="changeStatus(ticket, 'InProgress')">Принять в работу</button>
        </div>
        <div v-if="!isCommandant && ticket.status === 'InProgress'" class="ticket-actions finish-actions">
          <textarea v-model="completionText[ticket.id]" rows="2" maxlength="500" placeholder="Что было сделано? (необязательно)"></textarea>
          <button :disabled="busyId === ticket.id" @click="changeStatus(ticket, 'Closed')">Завершить заявку</button>
        </div>
      </article>
    </section>
    <p v-else-if="user" class="notice">{{ isCommandant ? 'Обращений пока нет. Создайте первое обращение.' : 'Назначенных вам заявок пока нет.' }}</p>
  </main>
</template>
