<script setup lang="ts">
import { computed, onMounted, onBeforeUnmount, ref } from 'vue'
import { useAccountStore } from '@/stores/account'
import { useBotStore } from '@/stores/bot'
import { useMarketStore } from '@/stores/market'
import { useCredentialsStore } from '@/stores/credentials'
import { useSetupStore } from '@/stores/setup'
import BalanceTable from '@/components/BalanceTable.vue'
import TickerCard from '@/components/TickerCard.vue'
import Tooltip from '@/components/Tooltip.vue'

const account = useAccountStore()
const bot = useBotStore()
const market = useMarketStore()
const credentials = useCredentialsStore()
const setup = useSetupStore()

const watchedSymbols = computed(() => bot.config?.watchedSymbols ?? [])
const hasCredentials = computed(() => credentials.items.some((c) => c.isActive && c.isTestnet === !setup.isLive))

const tickerCards = computed(() =>
  watchedSymbols.value
    .map((s) => market.tickers[s])
    .filter((t): t is NonNullable<typeof t> => !!t),
)

let started = false
async function start() {
  if (started) return
  started = true
  await Promise.all([bot.refresh(), credentials.refresh(), setup.refresh()])
  if (hasCredentials.value) await account.refresh()
  if (watchedSymbols.value.length) {
    await market.snapshotTickers(watchedSymbols.value)
    await Promise.all(watchedSymbols.value.map((s) => market.watchTicker(s)))
  }
}

const refreshing = ref(false)
async function refreshBalances() {
  refreshing.value = true
  await account.refresh()
  refreshing.value = false
}

onMounted(start)

onBeforeUnmount(() => {
  for (const s of watchedSymbols.value) {
    void market.unwatchTicker(s)
  }
})
</script>

<template>
  <div>
    <div class="panel banner" :class="setup.isLive ? 'banner-live' : 'banner-practice'">
      <div>
        <strong>{{ setup.isLive ? 'LIVE TRADING' : 'PRACTICE MODE' }}</strong>
        <span v-if="setup.isLive"> — orders use real money.</span>
        <span v-else> — no real money at risk. Switch to live trading from Settings when you're ready.</span>
      </div>
    </div>

    <div class="panel">
      <h2>
        Watchlist
        <Tooltip text="Live prices for the coins you're following. Updates a few times per second straight from Bybit." />
      </h2>
      <div v-if="tickerCards.length" class="cards">
        <TickerCard v-for="t in tickerCards" :key="t.symbol" :ticker="t" />
      </div>
      <div v-else class="text-dim">No coins to watch yet — pick some in Settings.</div>
    </div>

    <div class="panel">
      <div class="row" style="justify-content: space-between">
        <h2 style="margin: 0">
          Your Balance
          <Tooltip text="What's in the connected Bybit wallet. In Practice Mode this is your testnet balance; in Live, your real money." />
        </h2>
        <button @click="refreshBalances" :disabled="refreshing">{{ refreshing ? 'Refreshing…' : 'Refresh' }}</button>
      </div>
      <div v-if="!hasCredentials" class="text-dim" style="margin-top: 8px">
        <span v-if="setup.isLive">Save Live Trading API keys in <RouterLink to="/settings">Settings</RouterLink> to view your real balance.</span>
        <span v-else>Save Practice Mode API keys in <RouterLink to="/settings">Settings</RouterLink> to view your practice balance.</span>
      </div>
      <div v-else-if="account.error" class="error">{{ account.error }}</div>
      <BalanceTable v-else :balances="account.balances" />
    </div>
  </div>
</template>

<style scoped>
.cards {
  display: flex;
  gap: 12px;
  flex-wrap: wrap;
}

.banner {
  font-size: 13px;
}
.banner-practice { border-color: var(--green); background: rgba(63, 185, 80, 0.08); }
.banner-live { border-color: var(--red); background: rgba(248, 81, 73, 0.08); }
</style>
