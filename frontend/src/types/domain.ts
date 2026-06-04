export interface HealthResponse {
  status: string
  mode: string
  reachable: boolean
}

export type TradingMode = 'Practice' | 'Live'

export interface SetupStatus {
  needsOnboarding: boolean
  mode: TradingMode
  hasPracticeCredentials: boolean
  hasLiveCredentials: boolean
  bybitReachable: boolean
}

export interface CredentialView {
  id: number
  exchange: string
  label: string
  isTestnet: boolean
  isActive: boolean
  createdUtc: string
  lastVerifiedUtc: string | null
}

export interface SaveCredentialRequest {
  exchange: string
  label: string
  apiKey: string
  apiSecret: string
  isTestnet: boolean
}

export interface BotConfigDto {
  isRunning: boolean
  mode: TradingMode
  pollIntervalMs: number
  watchedSymbols: string[]
  defaultSymbol: string
  maxOrderNotional: number
}

export interface UpdateBotConfigRequest {
  isRunning?: boolean
  pollIntervalMs?: number
  watchedSymbols?: string[]
  defaultSymbol?: string
  maxOrderNotional?: number
}

export interface Balance {
  asset: string
  total: number
  available: number
  locked: number
}

export interface Ticker {
  symbol: string
  lastPrice: number
  bidPrice: number | null
  askPrice: number | null
  high24h: number | null
  low24h: number | null
  volume24h: number | null
  turnover24h: number | null
  priceChangePercent24h: number | null
  timestamp: string
}

export interface Kline {
  symbol: string
  openTime: string
  open: number
  high: number
  low: number
  close: number
  volume: number
  turnover: number
}

export interface OrderBookLevel {
  price: number
  quantity: number
}

export interface OrderBook {
  symbol: string
  bids: OrderBookLevel[]
  asks: OrderBookLevel[]
  timestamp: string
}

export interface SymbolInfo {
  symbol: string
  baseAsset: string
  quoteAsset: string
  minOrderQty: number
  maxOrderQty: number
  qtyStep: number
  minOrderValue: number
  tickSize: number
  status: string
}

export interface PlaceOrderRequest {
  symbol: string
  side: 'Buy' | 'Sell'
  type: 'Market' | 'Limit'
  quantity: number
  price?: number | null
  timeInForce?: 'GTC' | 'IOC' | 'FOK' | 'PostOnly'
  clientOrderId?: string | null
  marketUnit?: 'baseCoin' | 'quoteCoin' | null
}

export interface OrderDto {
  orderId: string
  clientOrderId: string | null
  symbol: string
  side: string
  type: string
  quantity: number
  price: number | null
  filledQuantity: number
  averagePrice: number | null
  status: string
  createdAt: string
  updatedAt: string
}

export interface StrategyParameterInfo {
  key: string
  label: string
  help: string
  default: number
  min: number
  max: number
  step: number
  unit: string
}

export interface StrategyView {
  name: string
  title: string
  description: string
  enabled: boolean
  parametersJson: string
  parameters: StrategyParameterInfo[]
  lastEvaluatedUtc: string | null
  lastSignal: string | null
}

export interface UpdateStrategyRequest {
  enabled?: boolean
  parametersJson?: string
}
