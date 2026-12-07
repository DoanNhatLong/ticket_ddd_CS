import { usePromotionStatus } from '../hooks/usePromotionStatus'

interface PromotionPageProps {
  code: string
}

/** Live view of a promotion's stored numbers, used to watch the concurrency experiment. */
export function PromotionPage({ code }: PromotionPageProps) {
  const { status, error } = usePromotionStatus(code)

  if (!status) {
    return error ? <div className="alert">{error}</div> : <div className="placeholder">Loading promotion…</div>
  }

  const { totalQuantity, remainingQuantity, claimCount, claimsByServer } = status
  const overClaimed = claimCount > totalQuantity
  // Every claim takes exactly one unit, so claimed + remaining must equal the total.
  const consistent = claimCount + remainingQuantity === totalQuantity
  const largest = Math.max(1, ...claimsByServer.map((server) => server.claims))

  return (
    <section className="promotion" aria-live="polite">
      <h2>Promotion {status.code}</h2>
      {error && <div className="alert">Showing the last known numbers. {error}</div>}

      <dl className="promotion-stats">
        <div className="promotion-stat">
          <dt>Total quantity</dt>
          <dd>{totalQuantity}</dd>
        </div>
        <div className="promotion-stat">
          <dt>Remaining (stored)</dt>
          <dd>{remainingQuantity}</dd>
        </div>
        <div className={overClaimed ? 'promotion-stat bad' : 'promotion-stat'}>
          <dt>Claims recorded</dt>
          <dd>{claimCount}</dd>
        </div>
      </dl>

      {consistent && !overClaimed ? (
        <div className="promotion-verdict good">Data is consistent: claims + remaining = total.</div>
      ) : (
        <div className="alert">
          Data is inconsistent: {claimCount} claims + {remainingQuantity} remaining ={' '}
          {claimCount + remainingQuantity}, but the total is {totalQuantity}.
          {overClaimed && ` ${claimCount - totalQuantity} claims too many.`}
        </div>
      )}

      <div className="promotion-servers">
        <h3>Claims per server</h3>
        {claimsByServer.length === 0 && <p className="promotion-empty">No claims yet.</p>}
        <ul>
          {claimsByServer.map((server) => (
            <li key={server.servedBy}>
              <span>{server.servedBy}</span>
              <span className="promotion-bar" aria-hidden="true">
                <span style={{ width: `${(server.claims / largest) * 100}%` }} />
              </span>
              <strong>{server.claims}</strong>
            </li>
          ))}
        </ul>
      </div>
    </section>
  )
}
