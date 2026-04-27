import { http } from './http'
import type { SymbolInfo, Ticker } from '@/types/domain'

export async function getInstruments(): Promise<SymbolInfo[]> {
  const { data } = await http.get<SymbolInfo[]>('/market/instruments')
  return data
}

export async function getTickers(symbols: string[]): Promise<Ticker[]> {
  const params = symbols.length ? { symbols: symbols.join(',') } : {}
  const { data } = await http.get<Ticker[]>('/market/tickers', { params })
  return data
}
