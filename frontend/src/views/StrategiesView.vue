<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useBotStore } from '@/stores/bot'
import { useStrategiesStore } from '@/stores/strategies'
import Tooltip from '@/components/Tooltip.vue'
import type { StrategyView } from '@/types/domain'

const strategies = useStrategiesStore()
const bot = useBotStore()
const editing = ref<Record<string, string>>({})

onMounted(async () => {
  await Promise.all([strategies.refresh(), bot.refresh()])
})

async function toggle(s: StrategyView) {
  await strategies.update(s.name, { enabled: !s.enabled })
}

async function saveParams(s: StrategyView) {
  const text = editing.value[s.name] ?? s.parametersJson
  await strategies.update(s.name, { parametersJson: text })
  delete editing.value[s.name]
}
</script>

<template>
  <div>
    <div class="panel">
      <div class="row" style="justify-content: space-between">
        <h2 style="margin: 0">
          Trading Bot
          <Tooltip text="A 'strategy' is a small piece of code that decides when to Buy or Sell. The bot checks each enabled strategy on every tick. It only places real orders when 'Bot status' is RUNNING in Settings." />
        </h2>
        <button @click="strategies.refresh()">Refresh</button>
      </div>
      <p class="text-dim" style="margin-top: 8px">
        These are the trading strategies installed in the app. Each one is evaluated on a regular
        interval; when the bot is running, Buy/Sell signals are sent to Bybit.
        <br />
        <strong v-if="bot.config?.isRunning" class="text-green">Bot is RUNNING</strong>
        <strong v-else class="text-dim">Bot is STOPPED — signals are logged only</strong>
        — change this in Settings.
      </p>
      <div v-if="strategies.error" class="error">{{ strategies.error }}</div>
    </div>

    <div v-for="s in strategies.items" :key="s.name" class="panel">
      <div class="row" style="justify-content: space-between">
        <div>
          <strong style="font-size: 15px">{{ s.name }}</strong>
          <span v-if="s.enabled" class="text-green" style="margin-left: 8px">enabled</span>
          <span v-else class="text-dim" style="margin-left: 8px">disabled</span>
        </div>
        <button @click="toggle(s)" :class="{ primary: !s.enabled, danger: s.enabled }">
          {{ s.enabled ? 'Disable' : 'Enable' }}
        </button>
      </div>
      <div class="meta">
        <span class="text-dim">Last evaluated:</span>
        <span>{{ s.lastEvaluatedUtc ?? '—' }}</span>
        <span class="text-dim">Last signal:</span>
        <span>{{ s.lastSignal ?? '—' }}</span>
      </div>
      <label>
        <span class="row" style="gap: 4px; align-items: center">
          Parameters (JSON)
          <Tooltip text="Settings the strategy can read at runtime. Edit only if the strategy author told you to. Defaults to {} (empty)." />
        </span>
        <textarea
          :value="editing[s.name] ?? s.parametersJson"
          rows="4"
          @input="editing[s.name] = ($event.target as HTMLTextAreaElement).value"
        />
      </label>
      <div class="row">
        <button class="primary" @click="saveParams(s)">Save parameters</button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.meta {
  display: grid;
  grid-template-columns: max-content 1fr max-content 1fr;
  gap: 8px 16px;
  font-size: 13px;
  margin: 8px 0 12px;
}
</style>
