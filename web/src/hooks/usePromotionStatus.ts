import { useEffect, useState } from 'react'
import { getPromotionStatus, type PromotionStatus } from '../api/promotions'

interface PromotionStatusState {
  status: PromotionStatus | null
  error: string | null
}

/**
 * Loads a promotion's status and keeps it fresh. The next request is only scheduled after the
 * previous one finished, and the last known numbers stay visible while a request fails.
 */
export function usePromotionStatus(code: string, intervalMs = 1000): PromotionStatusState {
  const [status, setStatus] = useState<PromotionStatus | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    let timer: number | undefined

    const load = async () => {
      try {
        const data = await getPromotionStatus(code, controller.signal)
        setStatus(data)
        setError(null)
      } catch (err) {
        if (controller.signal.aborted) return
        setError(err instanceof Error ? err.message : 'Could not load the promotion.')
      }
      if (!controller.signal.aborted) timer = window.setTimeout(load, intervalMs)
    }

    void load()

    return () => {
      controller.abort()
      window.clearTimeout(timer)
    }
  }, [code, intervalMs])

  return { status, error }
}
