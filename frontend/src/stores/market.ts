import { defineStore } from 'pinia'
import { reactive, ref } from 'vue'
import { getInstruments, getTickers } from '@/api/market'
import { subscribeOrderBook, subscribeTicker } from '@/realtime/marketHub'
import type { OrderBook, SymbolInfo, Ticker } from '@/types/domain'

export const useMarketStore = defineStore('market', () => {
  const tickers = reactive<Record<string, Ticker>>({})
  const book = ref<OrderBook | null>(null)
  const instruments = ref<SymbolInfo[]>([])
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)

  const tickerCleanups: Record<string, () => void> = {}
  let bookCleanup: (() => void) | null = null

  async function loadInstruments(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      instruments.value = await getInstruments()
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  function instrumentFor(symbol: string): SymbolInfo | undefined {
    if (!symbol) return undefined
    const upper = symbol.toUpperCase()
    return instruments.value.find((i) => i.symbol.toUpperCase() === upper)
  }

  async function snapshotTickers(symbols: string[]): Promise<void> {
    if (!symbols.length) return
    try {
      const list = await getTickers(symbols)
      list.forEach((t) => (tickers[t.symbol] = t))
    } catch (e) {
      error.value = (e as Error).message
    }
  }

  async function watchTicker(symbol: string): Promise<void> {
    if (tickerCleanups[symbol]) return
    const cleanup = await subscribeTicker(symbol, (t) => {
      tickers[t.symbol] = { ...(tickers[t.symbol] ?? t), ...t }
    })
    tickerCleanups[symbol] = cleanup
  }

  async function unwatchTicker(symbol: string): Promise<void> {
    const c = tickerCleanups[symbol]
    if (c) {
      c()
      delete tickerCleanups[symbol]
    }
  }

  async function watchOrderBook(symbol: string, depth = 50): Promise<void> {
    if (bookCleanup) {
      bookCleanup()
      bookCleanup = null
    }
    book.value = null
    bookCleanup = await subscribeOrderBook(symbol, depth, (b) => {
      book.value = b
    })
  }

  async function unwatchOrderBook(): Promise<void> {
    if (bookCleanup) {
      bookCleanup()
      bookCleanup = null
    }
    book.value = null
  }

  return {
    tickers,
    book,
    instruments,
    loading,
    error,
    loadInstruments,
    instrumentFor,
    snapshotTickers,
    watchTicker,
    unwatchTicker,
    watchOrderBook,
    unwatchOrderBook,
  }
})
