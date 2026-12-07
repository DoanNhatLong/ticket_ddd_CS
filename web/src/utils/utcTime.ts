/** "08:16:56" (UTC) from an ISO date-time string of the API. */
export function formatUtcTime(isoDateTime: string): string {
  return new Date(isoDateTime).toISOString().slice(11, 19)
}
