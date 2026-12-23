<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { createTicket, getLookups } from '../api/tickets.js'

const router = useRouter()
const form = ref({ title: '', roomId: '', description: '', assigneeUserId: '' })
const rooms = ref([])
const executors = ref([])
const error = ref('')
const loading = ref(true)
const saving = ref(false)

onMounted(async () => {
  try {
    const data = await getLookups()
    rooms.value = data.rooms
    executors.value = data.executors
  } catch (e) { error.value = e.message }
  finally { loading.value = false }
})

async function onCreate() {
  error.value = ''
  if (!form.value.title.trim() || form.value.title.trim().length < 5) { error.value = 'Тема должна содержать от 5 символов'; return }
  if (!form.value.roomId || !form.value.assigneeUserId) { error.value = 'Выберите комнату и исполнителя'; return }
  if (form.value.description.trim().length < 10) { error.value = 'Описание должно содержать не менее 10 символов'; return }
  saving.value = true
  try {
    await createTicket({ title: form.value.title.trim(), roomId: Number(form.value.roomId), description: form.value.description.trim(), assigneeUserId: Number(form.value.assigneeUserId) })
    router.push('/')
  } catch (e) { error.value = e.message }
  finally { saving.value = false }
}
</script>

<template>
  <main class="page page-narrow">
    <router-link class="back-link" to="/">← К обращениям</router-link>
    <p class="eyebrow">ПАНЕЛЬ КОМЕНДАНТА</p><h1>Новое обращение</h1>
    <p class="muted">Зарегистрируйте обращение жильца и сразу назначьте ответственного сотрудника.</p>
    <p v-if="loading" class="notice">Загружаем справочники…</p>
    <form v-else @submit.prevent="onCreate">
      <div class="field"><label for="title">Тема обращения</label><input id="title" v-model="form.title" maxlength="80" minlength="5" placeholder="Например, протекает кран" required /></div>
      <div class="field"><label for="room">Комната</label><select id="room" v-model="form.roomId" required><option value="" disabled>Выберите комнату</option><option v-for="room in rooms" :key="room.id" :value="room.id">{{ room.name }} — {{ Number(String(room.name).charAt(0)) }} этаж</option></select></div>
      <div class="field"><label for="assignee">Назначить исполнителя</label><select id="assignee" v-model="form.assigneeUserId" required><option value="" disabled>Выберите сотрудника</option><option v-for="person in executors" :key="person.id" :value="person.id">{{ person.name }} — {{ person.role }}</option></select></div>
      <div class="field"><label for="description">Описание проблемы</label><textarea id="description" v-model="form.description" rows="5" maxlength="500" minlength="10" placeholder="Опишите проблему подробнее…" required></textarea></div>
      <p v-if="error" class="field-error form-error" role="alert">{{ error }}</p>
      <button type="submit" :disabled="saving || !rooms.length || !executors.length">{{ saving ? 'Создаём…' : 'Создать и назначить' }}</button>
    </form>
  </main>
</template>
