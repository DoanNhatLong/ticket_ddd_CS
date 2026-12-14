import { useCallback, useEffect, useState } from 'react'
import { getOtpStatus, type OtpStatus } from '../api/otp'

interface OtpStatusState {
  status: OtpStatus | null
  error: string | null
  /** Loads the status now instead of waiting for the next poll, e.g. right after an action. */
  refresh: () => void
}

/**
 * Polls the customer's current code. The next request is only scheduled after the previous one
 * finished, and the last known status stays visible while a request fails.
 */
export function useOtpStatus(customerId: number, intervalMs = 1000): OtpStatusState {
  const [status, setStatus] = useState<OtpStatus | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    let timer: number | undefined

    const load = async () => {
      try {
        const data = await getOtpStatus(customerId, controller.signal)
        setStatus(data)
        setError(null)
      } catch (err) {
        if (controller.signal.aborted) return
        setError(err instanceof Error ? err.message : 'Could not load the code status.')
      }
      if (!controller.signal.aborted) timer = window.setTimeout(load, intervalMs)
    }

    void load()

    return () => {
      controller.abort()
      window.clearTimeout(timer)
    }
  }, [customerId, intervalMs, refreshKey])

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), [])

  return { status, error, refresh }
}
