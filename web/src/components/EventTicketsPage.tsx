import { useState } from 'react'
import { buyEventTicket, type EventPurchase } from '../api/events'
import { useEventTicketsPerServer } from '../hooks/useEventTicketsPerServer'
import { formatUtcTime } from '../utils/utcTime'

// The API copies behind nginx (monitoring/nginx/conf.d/default.conf).
const SERVERS = ['api-1', 'api-2']

interface EventTicketsPageProps {
  code: string
}

/** Shows what each API copy says about the same event, to watch the stale-cache experiment. */
export function EventTicketsPage({ code }: EventTicketsPageProps) {
  const { answers, error } = useEventTicketsPerServer(code)
  const [purchase, setPurchase] = useState<EventPurchase | null>(null)
  const [purchaseError, setPurchaseError] = useState<string | null>(null)
  const [buying, setBuying] = useState(false)

  const servers = Object.values(answers).sort((a, b) => a.servedBy.localeCompare(b.servedBy))
  const disagree = new Set(servers.map((server) => server.availableTickets)).size > 1

  const buy = async (targetServer: string) => {
    setBuying(true)
    setPurchaseError(null)
    try {
      setPurchase(await buyEventTicket(code, targetServer))
    } catch (err) {
      setPurchaseError(err instanceof Error ? err.message : 'Could not buy a ticket.')
    } finally {
      setBuying(false)
    }
  }

  return (
    <section className="promotion" aria-live="polite">
      <h2>{servers[0]?.name ?? code}</h2>
      {error && <div className="alert">{error}</div>}

      <dl className="promotion-stats">
        {servers.map((server) => (
          <div key={server.servedBy} className={disagree ? 'promotion-stat bad' : 'promotion-stat'}>
            <dt>{server.servedBy} says: tickets left</dt>
            <dd>{server.availableTickets}</dd>
            <dd className="promotion-note">Read from the database at {formatUtcTime(server.readFromDatabaseAtUtc)} UTC</dd>
          </div>
        ))}
      </dl>

      {disagree && <div className="alert">The servers disagree, although they share one database.</div>}

      <div className="promotion-actions">
        {SERVERS.map((server) => (
          <button
            key={server}
            type="button"
            className="primary-button"
            onClick={() => buy(server)}
            disabled={buying}
          >
            Buy 1 ticket on {server}
          </button>
        ))}
      </div>
      {purchase && (
        <p>
          Sold by {purchase.servedBy}. The database now has{' '}
          <strong>{purchase.availableTicketsInDatabase}</strong> tickets left.
        </p>
      )}
      {purchaseError && <div className="alert">{purchaseError}</div>}
    </section>
  )
}
