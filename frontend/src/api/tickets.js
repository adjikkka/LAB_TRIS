import { requestJson } from './http.js'
import { getToken } from '../services/auth.js'

const useMock = (import.meta.env.VITE_USE_MOCK ?? 'false') === 'true'

async function call(path, options) {
  if (useMock) throw new Error('Для ролевого режима необходимо подключить backend: установите VITE_USE_MOCK=false')
  return requestJson(path, { ...options, token: getToken() })
}

export const getTickets = (status = '') => {
  const query = status ? `?status=${encodeURIComponent(status)}` : ''
  return call(`/api/tickets${query}`)
}
export const deleteTicket = (id) => call(`/api/tickets/${id}`, { method: 'DELETE' })
export const getLookups = () => call('/api/tickets/lookups')
export const createTicket = (body) => call('/api/tickets', { method: 'POST', data: body })
export const updateTicketStatus = (id, status, completionComment = '') =>
  call(`/api/tickets/${id}/status`, { method: 'PATCH', data: { status, completionComment } })
export const assignTicket = (id, assigneeUserId) =>
  call(`/api/tickets/${id}/assignee`, { method: 'PATCH', data: { assigneeUserId } })
