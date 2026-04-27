import { http } from './http'
import type { Balance } from '@/types/domain'

export async function getBalances(): Promise<Balance[]> {
  const { data } = await http.get<Balance[]>('/account/balances')
  return data
}
