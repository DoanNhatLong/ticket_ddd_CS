import { useOtpStatus } from '../hooks/useOtpStatus'
import { OtpManualPanel } from './OtpManualPanel'
import { OtpStatusCard } from './OtpStatusCard'

interface OtpPageProps {
  customerId: number
}

/**
 * One-time code demo on Redis: sending uses MULTI/EXEC, checking uses a Lua script (or the
 * deliberately unsafe "naive" mode for comparison).
 */
export function OtpPage({ customerId }: OtpPageProps) {
  const { status, error, refresh } = useOtpStatus(customerId)

  return (
    <section className="promotion" aria-live="polite">
      <h2>One-time code (Redis Lua)</h2>
      <p className="promotion-empty">
        A code lives for 2 minutes, can be used once, and is locked after 3 wrong guesses.
      </p>
      {error && <div className="alert">Showing the last known status. {error}</div>}

      <OtpStatusCard status={status} />
      <OtpManualPanel customerId={customerId} onChanged={refresh} />
    </section>
  )
}
