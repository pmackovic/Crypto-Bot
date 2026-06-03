<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import {
  createChart,
  type CandlestickData,
  type IChartApi,
  type ISeriesApi,
  type Time,
} from 'lightweight-charts'
import { getKlines } from '@/api/market'

const props = withDefaults(defineProps<{ symbol: string; height?: number }>(), { height: 320 })

const intervals = [
  { label: '1m', value: '1' },
  { label: '5m', value: '5' },
  { label: '15m', value: '15' },
  { label: '1h', value: '60' },
  { label: '4h', value: '240' },
  { label: '1d', value: 'D' },
]

const interval = ref('60')
const loading = ref(false)
const error = ref<string | null>(null)

const containerEl = ref<HTMLElement | null>(null)
let chart: IChartApi | null = null
let series: ISeriesApi<'Candlestick'> | null = null

function cssVar(name: string, fallback: string): string {
  const v = getComputedStyle(document.documentElement).getPropertyValue(name).trim()
  return v || fallback
}

async function load() {
  if (!series || !props.symbol) return
  loading.value = true
  error.value = null
  try {
    const klines = await getKlines(props.symbol, interval.value, 300)
    const data: CandlestickData[] = klines.map((k) => ({
      time: Math.floor(new Date(k.openTime).getTime() / 1000) as number as Time,
      open: k.open,
      high: k.high,
      low: k.low,
      close: k.close,
    }))
    series.setData(data)
    chart?.timeScale().fitContent()
  } catch (e) {
    error.value = (e as Error).message
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  if (!containerEl.value) return
  const green = cssVar('--green', '#3fb950')
  const red = cssVar('--red', '#f85149')
  const border = cssVar('--border', '#30363d')
  const textDim = cssVar('--text-dim', '#8b949e')

  chart = createChart(containerEl.value, {
    autoSize: true,
    height: props.height,
    layout: {
      background: { color: 'transparent' },
      textColor: textDim,
    },
    grid: {
      vertLines: { color: border },
      horzLines: { color: border },
    },
    timeScale: { timeVisible: true, secondsVisible: false, borderColor: border },
    rightPriceScale: { borderColor: border },
    crosshair: { mode: 0 },
  })
  series = chart.addCandlestickSeries({
    upColor: green,
    borderUpColor: green,
    wickUpColor: green,
    downColor: red,
    borderDownColor: red,
    wickDownColor: red,
  })
  void load()
})

onBeforeUnmount(() => {
  chart?.remove()
  chart = null
  series = null
})

watch(() => props.symbol, load)
watch(interval, load)
</script>

<template>
  <div class="price-chart">
    <div
      class="row"
      style="justify-content: space-between; align-items: center; margin-bottom: 8px"
    >
      <div class="intervals">
        <button
          v-for="i in intervals"
          :key="i.value"
          type="button"
          :class="{ primary: interval === i.value }"
          @click="interval = i.value"
        >
          {{ i.label }}
        </button>
      </div>
      <span v-if="loading" class="text-dim" style="font-size: 12px">Loading…</span>
    </div>
    <div v-if="error" class="error">{{ error }}</div>
    <div ref="containerEl" class="chart" :style="{ height: height + 'px' }"></div>
  </div>
</template>

<style scoped>
.price-chart {
  width: 100%;
}

.intervals {
  display: flex;
  gap: 4px;
  flex-wrap: wrap;
}

.intervals button {
  padding: 4px 10px;
  font-size: 12px;
}

.chart {
  width: 100%;
}
</style>
