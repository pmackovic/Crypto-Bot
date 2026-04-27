<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useBotStore } from '@/stores/bot'
import { useMarketStore } from '@/stores/market'
import OrderBookTable from '@/components/OrderBookTable.vue'
import TickerCard from '@/components/TickerCard.vue'
import Tooltip from '@/components/Tooltip.vue'

const market = useMarketStore()
const bot = useBotStore()

const symbol = ref<string>('BTCUSDT')

const ticker = computed(() => market.tickers[symbol.value])
const book = computed(() => market.book)

const popularSymbols = ['BTCUSDT', 'ETHUSDT', 'SOLUSDT', 'XRPUSDT', 'BNBUSDT']

async function watchSymbol(next: string, prev?: string) {
  if (prev) {
    await market.unwatchTicker(prev)
  }
  await market.unwatchOrderBook()
  await market.snapshotTickers([next])
  await market.watchTicker(next)
  await market.watchOrderBook(next, 50)
}

onMounted(async () => {
  await bot.refresh()
  if (bot.config?.defaultSymbol) symbol.value = bot.config.defaultSymbol
  await watchSymbol(symbol.value)
})

watch(symbol, async (next, prev) => {
  await watchSymbol(next, prev)
})

onBeforeUnmount(() => {
  void market.unwatchTicker(symbol.value)
  void market.unwatchOrderBook()
})
</script>

<template>
  <div>
    <div class="panel">
      <div class="row" style="gap: 16px">
        <label style="flex-direction: row; align-items: center; gap: 8px">
          Coin
          <input v-model="symbol" type="text" style="text-transform: uppercase; width: 120px" />
        </label>
        <div class="row">
          <button v-for="s in popularSymbols" :key="s" @click="symbol = s" :class="{ primary: symbol === s }">
            {{ s.replace('USDT', '') }}
          </button>
        </div>
      </div>
    </div>

    <div class="grid-2">
      <div class="panel">
        <h2>
          Live price
          <Tooltip text="The latest price right now plus the 24-hour high, low, and percentage change." />
        </h2>
        <TickerCard v-if="ticker" :ticker="ticker" />
        <div v-else class="text-dim">Waiting for live price…</div>
      </div>
      <div class="panel">
        <h2>
          Buy &amp; sell offers ({{ symbol.replace('USDT', '') }})
          <Tooltip text="Real-time buy offers (green, want to buy) and sell offers (red, want to sell) from other traders. Top of the table is the closest to the current price." />
        </h2>
        <OrderBookTable :book="book" :depth="15" />
      </div>
    </div>
  </div>
</template>
