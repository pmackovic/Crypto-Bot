<script setup lang="ts">
import { computed } from 'vue'
import type { Ticker } from '@/types/domain'

const props = defineProps<{ ticker: Ticker }>()

const isUp = computed(() => (props.ticker.priceChangePercent24h ?? 0) >= 0)

function formatPercent(value: number | null): string {
  if (value === null || value === undefined) return '—'
  return `${(value * 100).toFixed(2)}%`
}

function formatNumber(value: number | null, decimals = 2): string {
  if (value === null || value === undefined) return '—'
  return value.toLocaleString(undefined, { maximumFractionDigits: decimals })
}
</script>

<template>
  <div class="card">
    <div class="symbol">{{ ticker.symbol }}</div>
    <div class="price" :class="{ up: isUp, down: !isUp }">
      {{ formatNumber(ticker.lastPrice, 4) }}
    </div>
    <div class="change" :class="{ up: isUp, down: !isUp }">
      {{ formatPercent(ticker.priceChangePercent24h) }}
    </div>
    <div class="meta">
      <div><span class="text-dim">24h H</span> {{ formatNumber(ticker.high24h, 4) }}</div>
      <div><span class="text-dim">24h L</span> {{ formatNumber(ticker.low24h, 4) }}</div>
      <div><span class="text-dim">Vol</span> {{ formatNumber(ticker.volume24h, 2) }}</div>
    </div>
  </div>
</template>

<style scoped>
.card {
  background: var(--panel-2);
  border: 1px solid var(--border);
  border-radius: 6px;
  padding: 14px;
  display: flex;
  flex-direction: column;
  gap: 4px;
  min-width: 180px;
}

.symbol {
  font-weight: 700;
  font-size: 14px;
  color: var(--text-dim);
}

.price {
  font-size: 22px;
  font-weight: 600;
}

.change {
  font-size: 13px;
  font-weight: 600;
}

.up { color: var(--green); }
.down { color: var(--red); }

.meta {
  display: flex;
  flex-direction: column;
  gap: 2px;
  font-size: 12px;
  margin-top: 6px;
}
</style>
