<script setup lang="ts">
import { computed, ref } from 'vue'
import { useMarketStore } from '@/stores/market'
import { useOrdersStore } from '@/stores/orders'
import Tooltip from './Tooltip.vue'

const props = defineProps<{ symbol: string; lastPrice?: number | null }>()
const orders = useOrdersStore()
const market = useMarketStore()

const side = ref<'Buy' | 'Sell'>('Buy')
const usdtAmount = ref<string>('25')
const submitting = ref(false)
const successMsg = ref<string | null>(null)
const presets = [10, 25, 100, 500]

const instrument = computed(() => market.instrumentFor(props.symbol))
const baseAsset = computed(() => instrument.value?.baseAsset ?? props.symbol)
const quoteAsset = computed(() => instrument.value?.quoteAsset ?? 'USDT')
const isUsdQuote = computed(() => /^(USDT|USDC|USD|DAI|BUSD|TUSD|FDUSD)$/i.test(quoteAsset.value))
const amountPrefix = computed(() => (isUsdQuote.value ? '$' : quoteAsset.value))

async function submit() {
  successMsg.value = null
  const amt = Number(usdtAmount.value)
  if (!Number.isFinite(amt) || amt <= 0) return
  submitting.value = true
  const o = await orders.place({
    symbol: props.symbol,
    side: side.value,
    type: 'Market',
    quantity: amt,
    marketUnit: 'quoteCoin',
    timeInForce: 'IOC',
  })
  submitting.value = false
  if (o) successMsg.value = `Order ${o.orderId} placed.`
}
</script>

<template>
  <form class="form" @submit.prevent="submit">
    <div class="row toggle">
      <button
        type="button"
        :class="['side-btn', 'buy', { active: side === 'Buy' }]"
        @click="side = 'Buy'"
      >
        Buy {{ baseAsset }}
      </button>
      <button
        type="button"
        :class="['side-btn', 'sell', { active: side === 'Sell' }]"
        @click="side = 'Sell'"
      >
        Sell {{ baseAsset }}
      </button>
    </div>

    <label>
      <span class="row" style="gap: 4px; align-items: center">
        Amount in {{ quoteAsset }}
        <Tooltip
          :text="`Spend this amount of ${quoteAsset} to buy ${baseAsset}, or receive this much ${quoteAsset} when selling.`"
        />
      </span>
      <div class="row" style="gap: 6px">
        <span class="prefix">{{ amountPrefix }}</span>
        <input v-model="usdtAmount" type="text" inputmode="decimal" />
      </div>
    </label>

    <div class="presets">
      <button v-for="p in presets" :key="p" type="button" @click="usdtAmount = String(p)">
        {{ amountPrefix }}{{ p }}
      </button>
    </div>

    <p v-if="lastPrice" class="text-dim summary">
      <span v-if="side === 'Buy'">
        Approx
        <strong>{{ (Number(usdtAmount) / lastPrice || 0).toFixed(6) }} {{ baseAsset }}</strong> at
        ~{{ amountPrefix }}{{ lastPrice.toLocaleString() }} per {{ baseAsset }}.
      </span>
      <span v-else>
        Sell ~<strong
          >{{ (Number(usdtAmount) / lastPrice || 0).toFixed(6) }} {{ baseAsset }}</strong
        >
        to receive ~{{ amountPrefix }}{{ Number(usdtAmount).toLocaleString() }}.
      </span>
    </p>

    <div v-if="orders.error" class="error">{{ orders.error }}</div>
    <div v-if="successMsg" class="success">{{ successMsg }}</div>

    <button
      type="submit"
      :class="['primary', 'submit', side === 'Buy' ? 'go-buy' : 'go-sell']"
      :disabled="submitting || !Number(usdtAmount)"
    >
      {{
        submitting
          ? 'Placing…'
          : `${side === 'Buy' ? 'Buy' : 'Sell'} ${amountPrefix}${usdtAmount} of ${baseAsset}`
      }}
    </button>
  </form>
</template>

<style scoped>
.form {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.toggle {
  gap: 8px;
}

.side-btn {
  flex: 1;
  padding: 10px;
  font-weight: 700;
  font-size: 14px;
}

.side-btn.buy.active {
  background: var(--green);
  border-color: var(--green);
  color: #0d1117;
}

.side-btn.sell.active {
  background: var(--red);
  border-color: var(--red);
  color: white;
}

.prefix {
  display: inline-flex;
  align-items: center;
  background: var(--panel-2);
  border: 1px solid var(--border);
  border-right: none;
  padding: 0 10px;
  border-radius: 4px 0 0 4px;
  color: var(--text-dim);
}

.prefix + input {
  border-radius: 0 4px 4px 0;
  flex: 1;
}

.presets {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
}

.summary {
  font-size: 12px;
  margin: 4px 0 0;
}

.submit {
  padding: 12px;
  font-size: 14px;
}
.go-buy {
  background: var(--green);
  border-color: var(--green);
  color: #0d1117;
}
.go-sell {
  background: var(--red);
  border-color: var(--red);
  color: white;
}

.success {
  color: var(--green);
  background: rgba(63, 185, 80, 0.1);
  border: 1px solid var(--green);
  border-radius: 4px;
  padding: 8px 12px;
  font-size: 13px;
}
</style>
