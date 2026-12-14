import { apiFetch } from './http'

export type OtpVerifyMode = 'lua' | 'naive'
export type OtpVerifyOutcome = 'Verified' | 'Wrong' | 'Locked' | 'Expired'

export interface SentOtp {
  /** Returned only because this is a demo: there is no SMS or email. */
  code: string
  expiresInSeconds: number
  maxAttempts: number
}

export interface OtpVerifyResult {
  outcome: OtpVerifyOutcome
  attemptsLeft: number
  mode: OtpVerifyMode
}

export interface OtpStatus {
  active: boolean
  attempts: number
  maxAttempts: number
  secondsLeft: number
}

export function sendOtp(customerId: number): Promise<SentOtp> {
  return apiFetch<SentOtp>('/api/otp', { method: 'POST', customerId })
}

export function verifyOtp(customerId: number, code: string, mode: OtpVerifyMode): Promise<OtpVerifyResult> {
  return apiFetch<OtpVerifyResult>('/api/otp/verify', { method: 'POST', customerId, body: { code, mode } })
}

export function getOtpStatus(customerId: number, signal?: AbortSignal): Promise<OtpStatus> {
  return apiFetch<OtpStatus>('/api/otp', { customerId, signal })
}
