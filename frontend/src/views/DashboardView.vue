<script setup lang="ts">
import { computed, onMounted, onBeforeUnmount, ref, watch } from 'vue'
import { useAccountStore } from '@/stores/account'
import { useBotStore } from '@/stores/bot'
import { useMarketStore } from '@/stores/market'
import { useCredentialsStore } from '@/stores/credentials'
import { useSetupStore } from '@/stores/setup'
import BalanceTable from '@/components/BalanceTable.vue'
import SymbolSelector from '@/components/SymbolSelector.vue'
import TickerCard from '@/components/TickerCard.vue'
import Tooltip from '@/components/Tooltip.vue'

const account = useAccountStore()
const bot = useBotStore()
const market = useMarketStore()
const credentials = useCredentialsStore()
const setup = useSetupStore()

const watchedSymbols = computed(() => bot.config?.watchedSymbols ?? [])
const hasCredentials = computed(() =>
  credentials.items.some((c) => c.isActive && c.isTestnet === !setup.isLive),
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

const newSymbol = ref('')

async function addSymbol(sym: string) {
  const symbol = sym.trim().toUpperCase()
  if (!symbol || watchedSymbols.value.includes(symbol)) return
  await bot.update({ watchedSymbols: [...watchedSymbols.value, symbol] })
  await market.snapshotTickers([symbol])
  await market.watchTicker(symbol)
}

async function removeSymbol(symbol: string) {
  await bot.update({ watchedSymbols: watchedSymbols.value.filter((s) => s !== symbol) })
  await market.unwatchTicker(symbol)
}

// SymbolSelector is single-select; react to a pick, then clear it for the next add.
watch(newSymbol, async (sym) => {
  if (!sym) return
  await addSymbol(sym)
  newSymbol.value = ''
})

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
        <span v-else>
          — no real money at risk. Switch to live trading from Settings when you're ready.</span
        >
      </div>
    </div>

    <div class="panel">
      <div class="row" style="justify-content: space-between; align-items: flex-start; gap: 12px">
        <h2 style="margin: 0">
          Watchlist
          <Tooltip
            text="Live prices for the coins you're following. Updates a few times per second straight from Bybit. Add or remove any coin right here."
          />
        </h2>
        <SymbolSelector v-model="newSymbol" placeholder="Add any coin…" />
      </div>
      <div v-if="watchedSymbols.length" class="cards">
        <div v-for="s in watchedSymbols" :key="s" class="card-wrap">
          <button class="remove" title="Remove from watchlist" @click="removeSymbol(s)">×</button>
          <TickerCard v-if="market.tickers[s]" :ticker="market.tickers[s]" />
          <div v-else class="panel placeholder text-dim">{{ s }} — loading…</div>
        </div>
      </div>
      <div v-else class="text-dim" style="margin-top: 8px">
        No coins to watch yet — add one above.
      </div>
    </div>

    <div class="panel">
      <div class="row" style="justify-content: space-between">
        <h2 style="margin: 0">
          Your Balance
          <Tooltip
            text="What's in the connected Bybit wallet. In Practice Mode this is your testnet balance; in Live, your real money."
          />
        </h2>
        <button @click="refreshBalances" :disabled="refreshing">
          {{ refreshing ? 'Refreshing…' : 'Refresh' }}
        </button>
      </div>
      <div v-if="!hasCredentials" class="text-dim" style="margin-top: 8px">
        <span v-if="setup.isLive"
          >Save Live Trading API keys in <RouterLink to="/settings">Settings</RouterLink> to view
          your real balance.</span
        >
        <span v-else
          >Save Practice Mode API keys in <RouterLink to="/settings">Settings</RouterLink> to view
          your practice balance.</span
        >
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
  margin-top: 12px;
}

.card-wrap {
  position: relative;
}

.card-wrap .remove {
  position: absolute;
  top: -6px;
  right: -6px;
  z-index: 2;
  width: 20px;
  height: 20px;
  padding: 0;
  line-height: 1;
  border-radius: 50%;
  font-size: 14px;
  color: var(--text-dim);
}

.card-wrap .remove:hover {
  color: white;
  background: var(--red);
  border-color: var(--red);
}

.placeholder {
  display: flex;
  align-items: center;
  justify-content: center;
  min-width: 140px;
  min-height: 72px;
  font-size: 13px;
}

.banner {
  font-size: 13px;
}
.banner-practice {
  border-color: var(--green);
  background: rgba(63, 185, 80, 0.08);
}
.banner-live {
  border-color: var(--red);
  background: rgba(248, 81, 73, 0.08);
}
</style>
