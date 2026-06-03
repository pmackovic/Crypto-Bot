<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useBotStore } from '@/stores/bot'
import { useCredentialsStore } from '@/stores/credentials'
import { useHealthStore } from '@/stores/health'
import { useSetupStore } from '@/stores/setup'
import ApiCredentialForm from '@/components/ApiCredentialForm.vue'
import LiveModeSwitch from '@/components/LiveModeSwitch.vue'
import SymbolSelector from '@/components/SymbolSelector.vue'
import Tooltip from '@/components/Tooltip.vue'

const bot = useBotStore()
const credentials = useCredentialsStore()
const health = useHealthStore()
const setup = useSetupStore()

const watchedSymbols = ref<string[]>([])
const pollInput = ref<number>(5000)
const defaultSymbol = ref<string>('BTCUSDT')
const maxNotional = ref<number>(100)

onMounted(async () => {
  await Promise.all([bot.refresh(), credentials.refresh(), health.refresh(), setup.refresh()])
  if (bot.config) {
    watchedSymbols.value = [...bot.config.watchedSymbols]
    pollInput.value = bot.config.pollIntervalMs
    defaultSymbol.value = bot.config.defaultSymbol
    maxNotional.value = bot.config.maxOrderNotional
  }
})

watch(
  () => bot.config,
  (cfg) => {
    if (!cfg) return
    watchedSymbols.value = [...cfg.watchedSymbols]
    pollInput.value = cfg.pollIntervalMs
    defaultSymbol.value = cfg.defaultSymbol
    maxNotional.value = cfg.maxOrderNotional
  },
)

async function toggleRunning() {
  await bot.update({ isRunning: !bot.config?.isRunning })
}

async function saveBot() {
  await bot.update({
    pollIntervalMs: Number(pollInput.value),
    watchedSymbols: watchedSymbols.value,
    defaultSymbol: defaultSymbol.value.toUpperCase(),
    maxOrderNotional: Number(maxNotional.value),
  })
}
</script>

<template>
  <div>
    <div class="panel">
      <h2>Trading Mode</h2>
      <LiveModeSwitch />
    </div>

    <div class="panel">
      <h2>
        Bybit API Credentials
        <Tooltip
          text="API keys let CryptoBot read your balance and place orders on your behalf. They're encrypted on your computer and never leave it."
        />
      </h2>
      <p class="text-dim">
        You'll have separate keys for <strong class="text-green">Practice Mode</strong> (testnet)
        and <strong class="text-red">Live Trading</strong> (real money). Mark the checkbox below
        accordingly when saving each set.
      </p>
      <ApiCredentialForm />
      <h3 style="font-size: 13px; margin-top: 16px">Saved keys</h3>
      <table v-if="credentials.items.length">
        <thead>
          <tr>
            <th>Label</th>
            <th>Mode</th>
            <th>Active</th>
            <th>Last verified</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="c in credentials.items" :key="c.id">
            <td>{{ c.label }}</td>
            <td>
              <span :class="c.isTestnet ? 'text-green' : 'text-red'">
                {{ c.isTestnet ? 'Practice' : 'Live' }}
              </span>
            </td>
            <td>{{ c.isActive ? 'Yes' : 'No' }}</td>
            <td>{{ c.lastVerifiedUtc ?? '—' }}</td>
            <td><button class="danger" @click="credentials.remove(c.id)">Delete</button></td>
          </tr>
        </tbody>
      </table>
      <div v-else class="text-dim">No keys saved yet.</div>
    </div>

    <div class="panel">
      <h2>
        Bot Settings
        <Tooltip
          text="Settings that control how the trading bot watches the market and limits each order. The bot only acts when 'Bot status' is RUNNING and at least one strategy is enabled."
        />
      </h2>
      <div v-if="bot.error" class="error">{{ bot.error }}</div>
      <div v-if="bot.config">
        <div class="row" style="justify-content: space-between; margin-bottom: 12px">
          <div>
            <strong>Bot status:</strong>
            <span
              :class="bot.config.isRunning ? 'text-green' : 'text-dim'"
              style="margin-left: 6px"
            >
              {{ bot.config.isRunning ? 'RUNNING' : 'STOPPED' }}
            </span>
            <p class="text-dim" style="margin: 4px 0 0; font-size: 12px">
              When stopped, strategy signals are logged only — orders are not placed.
            </p>
          </div>
          <button :class="bot.config.isRunning ? 'danger' : 'primary'" @click="toggleRunning">
            {{ bot.config.isRunning ? 'Stop bot' : 'Start bot' }}
          </button>
        </div>

        <div class="grid-2">
          <label>
            <span class="row" style="gap: 4px; align-items: center">
              Default coin
              <Tooltip text="The coin Buy &amp; Sell and Live Prices open with by default." />
            </span>
            <SymbolSelector v-model="defaultSymbol" />
          </label>
          <label>
            <span class="row" style="gap: 4px; align-items: center">
              Check market every (ms)
              <Tooltip
                text="How often the bot wakes up to check prices and ask each strategy 'Buy, sell, or do nothing?'. 5000 = 5 seconds."
              />
            </span>
            <input v-model.number="pollInput" type="number" min="250" />
          </label>
          <label style="grid-column: span 2">
            <span class="row" style="gap: 4px; align-items: center">
              Coins to watch
              <Tooltip
                text="The coins shown on the Home page and fed to the bot's strategies. Search and add as many as you like."
              />
            </span>
            <SymbolSelector v-model="watchedSymbols" multiple />
          </label>
          <label>
            <span class="row" style="gap: 4px; align-items: center">
              Max order size (USDT)
              <Tooltip
                text="The largest amount the bot is allowed to spend per order. Manually placed orders are also subject to this cap. Set to 0 to disable the cap."
              />
            </span>
            <input v-model.number="maxNotional" type="number" min="0" step="any" />
          </label>
        </div>
        <div class="row" style="margin-top: 12px">
          <button class="primary" @click="saveBot">Save bot settings</button>
        </div>
      </div>
    </div>
  </div>
</template>
