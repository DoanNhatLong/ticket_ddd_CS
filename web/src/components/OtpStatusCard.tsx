import type { OtpStatus } from '../api/otp'

interface OtpStatusCardProps {
  status: OtpStatus | null
}

/** What Redis currently holds for the customer's code (polled; the code itself is never shown). */
export function OtpStatusCard({ status }: OtpStatusCardProps) {
  if (!status) return <div className="placeholder">Loading code status…</div>

  const locked = status.active && status.attempts >= status.maxAttempts
  const state = !status.active ? 'No code' : locked ? 'Locked' : 'Waiting for entry'

  return (
    <dl className="promotion-stats">
      <div className={locked ? 'promotion-stat bad' : 'promotion-stat'}>
        <dt>Code</dt>
        <dd className="otp-state">{state}</dd>
      </div>
      <div className={locked ? 'promotion-stat bad' : 'promotion-stat'}>
        <dt>Wrong guesses</dt>
        <dd>
          {status.active ? status.attempts : 0}/{status.maxAttempts}
        </dd>
      </div>
      <div className="promotion-stat">
        <dt>Expires in</dt>
        <dd>{status.active ? `${status.secondsLeft}s` : '–'}</dd>
      </div>
    </dl>
  )
}
