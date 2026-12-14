import { useState } from 'react'
import { sendOtp, verifyOtp, type OtpVerifyMode, type OtpVerifyResult } from '../api/otp'

interface OtpManualPanelProps {
  customerId: number
  /** Called after every send or verify so the status card updates at once. */
  onChanged: () => void
}

interface Attempt extends OtpVerifyResult {
  id: number
  code: string
}

const OUTCOME_CLASS: Record<OtpVerifyResult['outcome'], string> = {
  Verified: 'otp-outcome good',
  Wrong: 'otp-outcome warn',
  Locked: 'otp-outcome bad',
  Expired: 'otp-outcome muted',
}

/** Send a code and enter codes by hand, one request at a time. */
export function OtpManualPanel({ customerId, onChanged }: OtpManualPanelProps) {
  const [sentCode, setSentCode] = useState<string | null>(null)
  const [code, setCode] = useState('')
  const [mode, setMode] = useState<OtpVerifyMode>('lua')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [attempts, setAttempts] = useState<Attempt[]>([])

  const run = async (action: () => Promise<void>) => {
    setBusy(true)
    setError(null)
    try {
      await action()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Request failed.')
    } finally {
      setBusy(false)
      onChanged()
    }
  }

  const send = () =>
    run(async () => {
      const sent = await sendOtp(customerId)
      setSentCode(sent.code)
      setCode('')
      setAttempts([])
    })

  const verify = () =>
    run(async () => {
      const result = await verifyOtp(customerId, code, mode)
      setAttempts((current) => [{ ...result, id: Date.now(), code }, ...current].slice(0, 10))
    })

  return (
    <section className="promotion-servers otp-panel">
      <h3>Try it by hand</h3>

      <div className="promotion-actions">
        <button type="button" className="primary-button" onClick={send} disabled={busy}>
          Send code
        </button>
        {sentCode && (
          <span className="otp-sent">
            Code sent (demo, normally by SMS): <strong>{sentCode}</strong>
          </span>
        )}
      </div>

      <form
        className="otp-form"
        onSubmit={(e) => {
          e.preventDefault()
          void verify()
        }}
      >
        <label>
          Code
          <input
            value={code}
            onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
            inputMode="numeric"
            placeholder="6 digits"
          />
        </label>
        <label>
          Mode
          <select value={mode} onChange={(e) => setMode(e.target.value as OtpVerifyMode)}>
            <option value="lua">lua (atomic)</option>
            <option value="naive">naive (separate commands)</option>
          </select>
        </label>
        <button type="submit" className="secondary-button" disabled={busy || code.length !== 6}>
          Verify
        </button>
        {sentCode && (
          <button type="button" className="link-button" onClick={() => setCode(sentCode)} disabled={busy}>
            Fill in the sent code
          </button>
        )}
      </form>

      {error && <div className="alert">{error}</div>}

      {attempts.length > 0 && (
        <ol className="otp-history">
          {attempts.map((a) => (
            <li key={a.id}>
              <code>{a.code}</code>
              <span className="otp-mode">{a.mode}</span>
              <span className={OUTCOME_CLASS[a.outcome]}>{a.outcome}</span>
              {a.outcome === 'Wrong' && <span className="otp-left">{a.attemptsLeft} left</span>}
            </li>
          ))}
        </ol>
      )}
    </section>
  )
}
