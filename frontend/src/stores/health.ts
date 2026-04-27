import { defineStore } from 'pinia'
import { ref } from 'vue'
import { getHealth } from '@/api/health'

export const useHealthStore = defineStore('health', () => {
  const mode = ref<string>('Practice')
  const reachable = ref<boolean>(false)
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)

  async function refresh(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      const h = await getHealth()
      mode.value = h.mode
      reachable.value = h.reachable
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  return { mode, reachable, loading, error, refresh }
})
