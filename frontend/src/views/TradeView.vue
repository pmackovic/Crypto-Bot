<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useBotStore } from '@/stores/bot'
import { useCredentialsStore } from '@/stores/credentials'
import { useMarketStore } from '@/stores/market'
import { useOrdersStore } from '@/stores/orders'
import { useSetupStore } from '@/stores/setup'
import OrderForm from '@/components/OrderForm.vue'
import PriceChart from '@/components/PriceChart.vue'
import QuickTradeForm from '@/components/QuickTradeForm.vue'
import SymbolSelector from '@/components/SymbolSelector.vue'
import Tooltip from '@/components/Tooltip.vue'

const bot = useBotStore()
const market = useMarketStore()
const orders = useOrdersStore()
const credentials = useCredentialsStore()
const setup = useSetupStore()

const symbol = ref('BTCUSDT')
const showAdvanced = ref(false)

const ticker = computed(() => market.tickers[symbol.value])
const baseAsset = computed(() => market.instrumentFor(symbol.value)?.baseAsset ?? symbol.value)
const quoteAsset = computed(() => market.instrumentFor(symbol.value)?.quoteAsset ?? 'USDT')
const hasMatchingCredentials = computed(() =>
  credentials.items.some((c) => c.isActive && c.isTestnet === !setup.isLive),
)

async function refresh() {
  await orders.refresh(symbol.value)
}

async function cancel(orderId: string) {
  await orders.cancel(symbol.value, orderId)
}

onMounted(async () => {
  await Promise.all([bot.refresh(), credentials.refresh(), setup.refresh()])
  if (bot.config?.defaultSymbol) symbol.value = bot.config.defaultSymbol
  await market.snapshotTickers([symbol.value])
  await market.watchTicker(symbol.value)
  if (hasMatchingCredentials.value) await refresh()
})

watch(symbol, async (next, prev) => {
  if (prev) await market.unwatchTicker(prev)
  await market.snapshotTickers([next])
  await market.watchTicker(next)
  if (hasMatchingCredentials.value) await refresh()
})

onBeforeUnmount(() => {
  void market.unwatchTicker(symbol.value)
})
</script>

<template>
  <div>
    <div class="panel">
      <div class="row" style="justify-content: space-between; align-items: flex-start">
        <div>
          <h2 style="margin: 0">Buy &amp; Sell</h2>
          <p class="text-dim" style="margin: 4px 0 0; font-size: 13px">
            <span v-if="setup.isLive" class="text-red"
              ><strong>Live Trading</strong> — orders use real money.</span
            >
            <span v-else class="text-green"
              ><strong>Practice Mode</strong> — no real money at risk.</span
            >
          </p>
        </div>
        <div class="row" style="gap: 8px; flex-wrap: wrap; justify-content: flex-end">
          <SymbolSelector v-model="symbol" />
        </div>
      </div>
    </div>

    <div class="panel">
      <h2 style="margin: 0 0 8px">
        {{ baseAsset }} price
        <Tooltip
          text="Candlestick chart of price over time. Each candle is green if price rose over that period, red if it fell. Pick a timeframe above the chart."
        />
      </h2>
      <PriceChart :symbol="symbol" />
    </div>

    <div class="grid-2">
      <div class="panel">
        <div
          class="row"
          style="justify-content: space-between; align-items: center; margin-bottom: 12px"
        >
          <h2 style="margin: 0">
            Trade {{ baseAsset }}
            <Tooltip
              :text="`Spend ${quoteAsset} to buy this coin, or sell some of this coin to receive ${quoteAsset} back. Uses Market orders so they fill at the current price.`"
            />
          </h2>
          <label class="checkbox advanced-toggle">
            <input v-model="showAdvanced" type="checkbox" />
            Show advanced
          </label>
        </div>

        <div v-if="!hasMatchingCredentials" class="text-dim">
          <span v-if="setup.isLive">No Live Trading credentials saved.</span>
          <span v-else>No Practice Mode credentials saved.</span>
          Add them in <RouterLink to="/settings">Settings</RouterLink>.
        </div>
        <template v-else>
          <QuickTradeForm v-if="!showAdvanced" :symbol="symbol" :last-price="ticker?.lastPrice" />
          <div v-else>
            <p class="text-dim" style="font-size: 12px; margin: 0 0 8px">
              Advanced: pick exact quantity, limit price, and time-in-force.
            </p>
            <OrderForm :symbol="symbol" :last-price="ticker?.lastPrice" />
          </div>
        </template>
      </div>

      <div class="panel">
        <div class="row" style="justify-content: space-between">
          <h2 style="margin: 0">
            Open Orders
            <Tooltip
              text="Orders that haven't fully filled yet. Cancel any time. Market orders usually fill instantly so they rarely appear here."
            />
          </h2>
          <button @click="refresh" :disabled="!hasMatchingCredentials">Refresh</button>
        </div>
        <div v-if="orders.error" class="error">{{ orders.error }}</div>
        <table v-if="orders.open.length">
          <thead>
            <tr>
              <th>Coin</th>
              <th>Action</th>
              <th>Type</th>
              <th>Qty</th>
              <th>Price</th>
              <th>Filled</th>
              <th>Status</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="o in orders.open" :key="o.orderId">
              <td>{{ o.symbol }}</td>
              <td>{{ o.side }}</td>
              <td>{{ o.type }}</td>
              <td>{{ o.quantity }}</td>
              <td>{{ o.price ?? '—' }}</td>
              <td>{{ o.filledQuantity }}</td>
              <td>{{ o.status }}</td>
              <td>
                <button class="danger" @click="cancel(o.orderId)">Cancel</button>
              </td>
            </tr>
          </tbody>
        </table>
        <div v-else class="text-dim">No open orders.</div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.advanced-toggle {
  flex-direction: row;
  align-items: center;
  font-size: 12px;
}
</style>
