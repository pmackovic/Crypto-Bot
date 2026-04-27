import { http } from './http'
import type { BotConfigDto, UpdateBotConfigRequest } from '@/types/domain'

export async function getBotConfig(): Promise<BotConfigDto> {
  const { data } = await http.get<BotConfigDto>('/bot/config')
  return data
}

export async function updateBotConfig(req: UpdateBotConfigRequest): Promise<BotConfigDto> {
  const { data } = await http.put<BotConfigDto>('/bot/config', req)
  return data
}
