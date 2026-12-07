import { apiFetch } from './http'

export interface PromotionClaimCount {
  servedBy: string
  claims: number
}

export interface PromotionStatus {
  code: string
  totalQuantity: number
  remainingQuantity: number
  claimCount: number
  claimsByServer: PromotionClaimCount[]
}

export function getPromotionStatus(code: string, signal?: AbortSignal): Promise<PromotionStatus> {
  return apiFetch<PromotionStatus>(`/api/promotions/${encodeURIComponent(code)}`, { signal })
}
