import { http } from './http'
import type { Kline, SymbolInfo, Ticker } from '@/types/domain'

export async function getInstruments(): Promise<SymbolInfo[]> {
  const { data } = await http.get<SymbolInfo[]>('/market/instruments')
  return data
}

export async function getTickers(symbols: string[]): Promise<Ticker[]> {
  const params = symbols.length ? { symbols: symbols.join(',') } : {}
  const { data } = await http.get<Ticker[]>('/market/tickers', { params })
  return data
}

export async function getKlines(symbol: string, interval: string, limit = 200): Promise<Kline[]> {
  const { data } = await http.get<Kline[]>('/market/klines', {
    params: { symbol, interval, limit },
  })
  return data
}
