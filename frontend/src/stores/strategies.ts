import { defineStore } from 'pinia'
import { ref } from 'vue'
import { listStrategies, updateStrategy } from '@/api/strategies'
import type { StrategyView, UpdateStrategyRequest } from '@/types/domain'

export const useStrategiesStore = defineStore('strategies', () => {
  const items = ref<StrategyView[]>([])
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)

  async function refresh(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      items.value = await listStrategies()
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function update(name: string, req: UpdateStrategyRequest): Promise<void> {
    error.value = null
    try {
      const updated = await updateStrategy(name, req)
      const idx = items.value.findIndex((s) => s.name === name)
      if (idx >= 0) items.value[idx] = updated
    } catch (e) {
      error.value = (e as Error).message
    }
  }

  return { items, loading, error, refresh, update }
})
