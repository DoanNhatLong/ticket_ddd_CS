import { useEffect, useState } from 'react'
import { getEventTickets, type EventTickets } from '../api/events'

interface EventTicketsPerServerState {
  /** The latest answer of each API copy, keyed by its name. */
  answers: Record<string, EventTickets>
  error: string | null
}

/**
 * Asks for an event's tickets again and again. The load balancer sends each request to one API
 * copy, so keeping the latest answer per copy shows what each of them currently believes.
 */
export function useEventTicketsPerServer(code: string, intervalMs = 700): EventTicketsPerServerState {
  const [answers, setAnswers] = useState<Record<string, EventTickets>>({})
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    let timer: number | undefined

    const load = async () => {
      try {
        const answer = await getEventTickets(code, controller.signal)
        setAnswers((current) => ({ ...current, [answer.servedBy]: answer }))
        setError(null)
      } catch (err) {
        if (controller.signal.aborted) return
        setError(err instanceof Error ? err.message : 'Could not load the event.')
      }
      if (!controller.signal.aborted) timer = window.setTimeout(load, intervalMs)
    }

    void load()

    return () => {
      controller.abort()
      window.clearTimeout(timer)
    }
  }, [code, intervalMs])

  return { answers, error }
}
