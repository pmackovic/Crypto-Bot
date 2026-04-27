import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import type { OrderBook, Ticker } from '@/types/domain'

let connection: HubConnection | null = null
const tickerHandlers = new Set<(t: Ticker) => void>()
const bookHandlers = new Set<(b: OrderBook) => void>()

function ensureConnection(): HubConnection {
  if (connection) return connection
  const url = import.meta.env.VITE_HUB_URL || '/hubs/market'
  connection = new HubConnectionBuilder()
    .withUrl(url)
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()
  connection.on('TickerUpdate', (payload: Ticker) => {
    for (const h of tickerHandlers) h(payload)
  })
  connection.on('OrderBookUpdate', (payload: OrderBook) => {
    for (const h of bookHandlers) h(payload)
  })
  return connection
}

async function start(): Promise<HubConnection> {
  const c = ensureConnection()
  if (c.state === HubConnectionState.Disconnected) {
    await c.start()
  }
  return c
}

export async function subscribeTicker(symbol: string, handler: (t: Ticker) => void): Promise<() => void> {
  const c = await start()
  tickerHandlers.add(handler)
  await c.invoke('SubscribeTicker', symbol)
  return async () => {
    tickerHandlers.delete(handler)
    try {
      await c.invoke('UnsubscribeTicker', symbol)
    } catch { /* noop */ }
  }
}

export async function subscribeOrderBook(
  symbol: string,
  depth: number,
  handler: (b: OrderBook) => void,
): Promise<() => void> {
  const c = await start()
  bookHandlers.add(handler)
  await c.invoke('SubscribeOrderBook', symbol, depth)
  return async () => {
    bookHandlers.delete(handler)
    try {
      await c.invoke('UnsubscribeOrderBook', symbol)
    } catch { /* noop */ }
  }
}
