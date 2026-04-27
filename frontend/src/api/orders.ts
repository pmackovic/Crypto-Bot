import { http } from './http'
import type { OrderDto, PlaceOrderRequest } from '@/types/domain'

export async function placeOrder(req: PlaceOrderRequest): Promise<OrderDto> {
  const { data } = await http.post<OrderDto>('/orders', req)
  return data
}

export async function getOpenOrders(symbol?: string): Promise<OrderDto[]> {
  const { data } = await http.get<OrderDto[]>('/orders/open', {
    params: symbol ? { symbol } : {},
  })
  return data
}

export async function cancelOrder(symbol: string, id: string): Promise<OrderDto> {
  const { data } = await http.delete<OrderDto>(`/orders/${symbol}/${id}`)
  return data
}
