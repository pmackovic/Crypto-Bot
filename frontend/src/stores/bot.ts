import { defineStore } from 'pinia'
import { ref } from 'vue'
import { getBotConfig, updateBotConfig } from '@/api/bot'
import type { BotConfigDto, UpdateBotConfigRequest } from '@/types/domain'

export const useBotStore = defineStore('bot', () => {
  const config = ref<BotConfigDto | null>(null)
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)

  async function refresh(): Promise<void> {
    loading.value = true
    error.value = null
    try {
      config.value = await getBotConfig()
    } catch (e) {
      error.value = (e as Error).message
    } finally {
      loading.value = false
    }
  }

  async function update(req: UpdateBotConfigRequest): Promise<void> {
    error.value = null
    try {
      config.value = await updateBotConfig(req)
    } catch (e) {
      error.value = (e as Error).message
    }
  }

  return { config, loading, error, refresh, update }
})
