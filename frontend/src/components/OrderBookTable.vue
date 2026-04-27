<script setup lang="ts">
import { computed } from 'vue'
import type { OrderBook } from '@/types/domain'

const props = defineProps<{ book: OrderBook | null; depth?: number }>()

const depth = computed(() => props.depth ?? 15)

const bids = computed(() => (props.book?.bids ?? []).slice(0, depth.value))
const asks = computed(() => (props.book?.asks ?? []).slice(0, depth.value).slice().reverse())

function fmt(n: number, d = 4): string {
  return n.toLocaleString(undefined, { maximumFractionDigits: d })
}
</script>

<template>
  <div class="book">
    <div class="side asks">
      <div class="head"><span>Price</span><span>Qty</span></div>
      <div v-for="(lvl, i) in asks" :key="`a${i}`" class="row ask">
        <span>{{ fmt(lvl.price) }}</span>
        <span>{{ fmt(lvl.quantity, 6) }}</span>
      </div>
    </div>
    <div class="side bids">
      <div class="head"><span>Price</span><span>Qty</span></div>
      <div v-for="(lvl, i) in bids" :key="`b${i}`" class="row bid">
        <span>{{ fmt(lvl.price) }}</span>
        <span>{{ fmt(lvl.quantity, 6) }}</span>
      </div>
    </div>
    <div v-if="!book" class="empty">Waiting for order book…</div>
  </div>
</template>

<style scoped>
.book {
  display: flex;
  flex-direction: column;
  font-family: 'Menlo', monospace;
  font-size: 12px;
  position: relative;
  min-height: 200px;
}

.side {
  display: flex;
  flex-direction: column;
}

.head {
  display: flex;
  justify-content: space-between;
  color: var(--text-dim);
  padding: 4px 8px;
  border-bottom: 1px solid var(--border);
}

.row {
  display: flex;
  justify-content: space-between;
  padding: 2px 8px;
}

.ask { color: var(--red); }
.bid { color: var(--green); }

.empty {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  color: var(--text-dim);
}
</style>
