import { defineStore } from 'pinia'
import { ref } from 'vue'
import { listStrategies, updateStrategy } from '@/api/strategies'
import type { StrategyView, UpdateStrategyRequest } from '@/types/domain'

// Guarantees every field the UI relies on is present, even if the backend
// returns an older response shape (e.g. before a restart picks up new fields).
function normalize(s: StrategyView): StrategyView {
  return {
    ...s,
    title: s.title || s.name,
    description: s.description || '',
    parametersJson: s.parametersJson || '{}',
    parameters: Array.isArray(s.parameters) ? s.parameters : [],
  }
}

export const useStrategiesStore = defineStore('strategies', () => {
  const items = ref<StrategyView[]>([])
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)

  async function refresh(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      items.value = (await listStrategies()).map(normalize)
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function update(name: string, req: UpdateStrategyRequest): Promise<void> {
    error.value = null
    try {
      const updated = normalize(await updateStrategy(name, req))
      const idx = items.value.findIndex((s) => s.name === name)
      if (idx >= 0) items.value[idx] = updated
    } catch (e) {
      error.value = (e as Error).message
    }
  }

  return { items, loading, error, refresh, update }
})
