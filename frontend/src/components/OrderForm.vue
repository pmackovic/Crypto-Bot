<script setup lang="ts">
import { ref } from 'vue'
import { useOrdersStore } from '@/stores/orders'
import type { PlaceOrderRequest } from '@/types/domain'

const props = defineProps<{ symbol: string; lastPrice?: number | null }>()
const orders = useOrdersStore()

const side = ref<'Buy' | 'Sell'>('Buy')
const type = ref<'Limit' | 'Market'>('Limit')
const quantity = ref<string>('0.001')
const price = ref<string>('')
const submitting = ref(false)
const successMsg = ref<string | null>(null)

async function submit() {
  successMsg.value = null
  submitting.value = true
  const req: PlaceOrderRequest = {
    symbol: props.symbol,
    side: side.value,
    type: type.value,
    quantity: Number(quantity.value),
    price: type.value === 'Limit' ? Number(price.value) : null,
    timeInForce: 'GTC',
  }
  const o = await orders.place(req)
  submitting.value = false
  if (o) successMsg.value = `Placed order ${o.orderId}`
}

function fillBest() {
  if (props.lastPrice) price.value = String(props.lastPrice)
}
</script>

<template>
  <form class="form" @submit.prevent="submit">
    <div class="row">
      <button
        type="button"
        :class="['side-btn', { active: side === 'Buy', buy: side === 'Buy' }]"
        @click="side = 'Buy'"
      >Buy</button>
      <button
        type="button"
        :class="['side-btn', { active: side === 'Sell', sell: side === 'Sell' }]"
        @click="side = 'Sell'"
      >Sell</button>
    </div>

    <label>
      Order type
      <select v-model="type">
        <option value="Limit">Limit</option>
        <option value="Market">Market</option>
      </select>
    </label>

    <label>
      Quantity
      <input v-model="quantity" type="text" inputmode="decimal" placeholder="0.001" />
    </label>

    <label v-if="type === 'Limit'">
      Price
      <div class="row">
        <input v-model="price" type="text" inputmode="decimal" placeholder="0.00" style="flex:1" />
        <button type="button" @click="fillBest">Last</button>
      </div>
    </label>

    <div v-if="orders.error" class="error">{{ orders.error }}</div>
    <div v-if="successMsg" class="success">{{ successMsg }}</div>

    <button type="submit" class="primary" :disabled="submitting">
      {{ submitting ? 'Placing…' : `${side} ${symbol}` }}
    </button>
  </form>
</template>

<style scoped>
.form {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.side-btn {
  flex: 1;
  padding: 10px;
  font-weight: 700;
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

.success {
  color: var(--green);
  background: rgba(63, 185, 80, 0.1);
  border: 1px solid var(--green);
  border-radius: 4px;
  padding: 8px 12px;
  font-size: 13px;
}
</style>
