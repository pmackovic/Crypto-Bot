import { defineStore } from 'pinia'
import { ref } from 'vue'
import { getBalances } from '@/api/account'
import type { Balance } from '@/types/domain'

export const useAccountStore = defineStore('account', () => {
  const balances = ref<Balance[]>([])
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)

  async function refresh(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      balances.value = await getBalances()
    } catch (e) {
      error.value = (e as Error).message
      balances.value = []
    } finally {
      loading.value = false
    }
  }

  return { balances, loading, error, refresh }
})
