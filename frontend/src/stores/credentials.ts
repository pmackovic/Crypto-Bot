import { defineStore } from 'pinia'
import { ref } from 'vue'
import {
  deleteCredential,
  listCredentials,
  saveCredential,
} from '@/api/credentials'
import type { CredentialView, SaveCredentialRequest } from '@/types/domain'

export const useCredentialsStore = defineStore('credentials', () => {
  const items = ref<CredentialView[]>([])
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)

  async function refresh(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      items.value = await listCredentials()
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function save(req: SaveCredentialRequest): Promise<void> {
    error.value = null
    try {
      await saveCredential(req)
      await refresh()
    } catch (e) {
      error.value = (e as Error).message
      throw e
    }
  }

  async function remove(id: number): Promise<void> {
    error.value = null
    try {
      await deleteCredential(id)
      await refresh()
    } catch (e) {
      error.value = (e as Error).message
    }
  }

  return { items, loading, error, refresh, save, remove }
})
