import { http } from './http'
import type { StrategyView, UpdateStrategyRequest } from '@/types/domain'

export async function listStrategies(): Promise<StrategyView[]> {
  const { data } = await http.get<StrategyView[]>('/strategies')
  return data
}

export async function updateStrategy(name: string, req: UpdateStrategyRequest): Promise<StrategyView> {
  const { data } = await http.put<StrategyView>(`/strategies/${name}`, req)
  return data
}
