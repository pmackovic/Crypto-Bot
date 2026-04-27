import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { getSetupStatus, setTradingMode } from '@/api/setup'
import type { SetupStatus, TradingMode } from '@/types/domain'

export const useSetupStore = defineStore('setup', () => {
  const status = ref<SetupStatus | null>(null)
  const loading = ref(false)
  const error = ref<string | null>(null)

  const needsOnboarding = computed(() => status.value?.needsOnboarding ?? true)
  const mode = computed<TradingMode>(() => status.value?.mode ?? 'Practice')
  const isLive = computed(() => mode.value === 'Live')
  const hasPractice = computed(() => status.value?.hasPracticeCredentials ?? false)
  const hasLive = computed(() => status.value?.hasLiveCredentials ?? false)

  async function refresh(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      status.value = await getSetupStatus()
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function changeMode(next: TradingMode, confirmed: boolean): Promise<boolean> {
    error.value = null
    try {
      await setTradingMode(next, confirmed)
      await refresh()
      return true
    } catch (e) {
      error.value = (e as Error).message
      return false
    }
  }

  return { status, loading, error, needsOnboarding, mode, isLive, hasPractice, hasLive, refresh, changeMode }
})
