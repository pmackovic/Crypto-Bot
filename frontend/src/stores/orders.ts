import { defineStore } from 'pinia'
import { ref } from 'vue'
import { cancelOrder, getOpenOrders, placeOrder } from '@/api/orders'
import type { OrderDto, PlaceOrderRequest } from '@/types/domain'

export const useOrdersStore = defineStore('orders', () => {
  const open = ref<OrderDto[]>([])
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)

  async function refresh(symbol?: string): Promise<void> {
    loading.value = true
    error.value = null
    try {
      open.value = await getOpenOrders(symbol)
    } catch (e) {
      error.value = (e as Error).message
      open.value = []
    } finally {
      loading.value = false
    }
  }

  async function place(req: PlaceOrderRequest): Promise<OrderDto | null> {
    error.value = null
    try {
      const o = await placeOrder(req)
      await refresh()
      return o
    } catch (e) {
      error.value = (e as Error).message
      return null
    }
  }

  async function cancel(symbol: string, id: string): Promise<void> {
    error.value = null
    try {
      await cancelOrder(symbol, id)
      await refresh()
    } catch (e) {
      error.value = (e as Error).message
    }
  }

  return { open, loading, error, refresh, place, cancel }
})
