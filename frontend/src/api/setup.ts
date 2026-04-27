import { http } from './http'
import type { SetupStatus, TradingMode } from '@/types/domain'

export async function getSetupStatus(): Promise<SetupStatus> {
  const { data } = await http.get<SetupStatus>('/setup/status')
  return data
}

export async function setTradingMode(mode: TradingMode, confirmed: boolean): Promise<{ mode: TradingMode }> {
  const { data } = await http.post<{ mode: TradingMode }>('/setup/mode', { mode, confirmed })
  return data
}
