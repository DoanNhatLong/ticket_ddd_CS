import { apiFetch } from './http'

export interface EventTickets {
  code: string
  name: string
  totalTickets: number
  availableTickets: number
  /** The API copy that answered. */
  servedBy: string
  /** When that copy last read these numbers from the database. */
  readFromDatabaseAtUtc: string
}

export interface EventPurchase {
  code: string
  availableTicketsInDatabase: number
  servedBy: string
}

export function getEventTickets(code: string, signal?: AbortSignal): Promise<EventTickets> {
  return apiFetch<EventTickets>(`/api/events/${encodeURIComponent(code)}`, { signal })
}

export function buyEventTicket(code: string, targetServer: string): Promise<EventPurchase> {
  return apiFetch<EventPurchase>(`/api/events/${encodeURIComponent(code)}/purchases`, {
    method: 'POST',
    targetServer,
  })
}
