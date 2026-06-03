<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useMarketStore } from '@/stores/market'
import type { SymbolInfo } from '@/types/domain'

const props = withDefaults(
  defineProps<{
    modelValue: string | string[]
    multiple?: boolean
    placeholder?: string
  }>(),
  { multiple: false, placeholder: 'Search any coin…' },
)

const emit = defineEmits<{ (e: 'update:modelValue', value: string | string[]): void }>()

const market = useMarketStore()

const MAX_RESULTS = 50
const query = ref('')
const open = ref(false)
const rootEl = ref<HTMLElement | null>(null)

const selected = computed<string[]>(() =>
  props.multiple
    ? ((props.modelValue as string[]) ?? [])
    : props.modelValue
      ? [props.modelValue as string]
      : [],
)

const tradeable = computed(() =>
  market.instruments.filter((i) => i.status?.toUpperCase() === 'TRADING'),
)

const filtered = computed(() => {
  const q = query.value.trim().toUpperCase()
  let list = tradeable.value
  if (q) {
    list = list.filter(
      (i) =>
        i.symbol.toUpperCase().includes(q) ||
        i.baseAsset.toUpperCase().includes(q) ||
        i.quoteAsset.toUpperCase().includes(q),
    )
  }
  if (props.multiple) {
    const sel = new Set(selected.value)
    list = list.filter((i) => !sel.has(i.symbol))
  }
  return list
})

const visible = computed(() => filtered.value.slice(0, MAX_RESULTS))
const truncated = computed(() => filtered.value.length > MAX_RESULTS)

function label(i: SymbolInfo): string {
  return `${i.baseAsset} / ${i.quoteAsset}`
}

function choose(i: SymbolInfo) {
  if (props.multiple) {
    emit('update:modelValue', [...selected.value, i.symbol])
    query.value = ''
  } else {
    emit('update:modelValue', i.symbol)
    query.value = i.symbol
    open.value = false
  }
}

function selectFirst() {
  const first = visible.value[0]
  if (first) choose(first)
}

function removeChip(symbol: string) {
  emit(
    'update:modelValue',
    selected.value.filter((s) => s !== symbol),
  )
}

function onFocus() {
  open.value = true
  if (!props.multiple) query.value = ''
}

function onClickOutside(e: MouseEvent) {
  if (rootEl.value && !rootEl.value.contains(e.target as Node)) {
    open.value = false
    if (!props.multiple) query.value = (props.modelValue as string) ?? ''
  }
}

onMounted(async () => {
  if (!market.instruments.length) await market.loadInstruments()
  if (!props.multiple) query.value = (props.modelValue as string) ?? ''
  document.addEventListener('click', onClickOutside)
})

onBeforeUnmount(() => document.removeEventListener('click', onClickOutside))

// Keep the single-select input text in sync when the value changes externally.
watch(
  () => props.modelValue,
  (v) => {
    if (!props.multiple && !open.value) query.value = (v as string) ?? ''
  },
)
</script>

<template>
  <div ref="rootEl" class="symbol-selector">
    <div v-if="multiple && selected.length" class="chips">
      <span v-for="s in selected" :key="s" class="chip">
        {{ s }}
        <button type="button" class="chip-x" @click="removeChip(s)" aria-label="Remove">×</button>
      </span>
    </div>
    <input
      v-model="query"
      type="text"
      class="ss-input"
      :placeholder="placeholder"
      style="text-transform: uppercase"
      @focus="onFocus"
      @keydown.enter.prevent="selectFirst"
    />
    <div v-if="open" class="dropdown">
      <div v-if="market.loading" class="ss-hint">Loading coins…</div>
      <template v-else>
        <button
          v-for="i in visible"
          :key="i.symbol"
          type="button"
          class="option"
          @click="choose(i)"
        >
          <span class="opt-sym">{{ i.symbol }}</span>
          <span class="opt-label text-dim">{{ label(i) }}</span>
        </button>
        <div v-if="!visible.length" class="ss-hint">No matching coins.</div>
        <div v-else-if="truncated" class="ss-hint">
          Showing first {{ MAX_RESULTS }} — refine your search.
        </div>
      </template>
    </div>
  </div>
</template>

<style scoped>
.symbol-selector {
  position: relative;
  min-width: 180px;
}

.chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  margin-bottom: 6px;
}

.chip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  background: var(--panel-2);
  border: 1px solid var(--border);
  border-radius: 4px;
  padding: 2px 6px;
  font-size: 12px;
}

.chip-x {
  background: none;
  border: none;
  color: var(--text-dim);
  cursor: pointer;
  padding: 0 2px;
  font-size: 14px;
  line-height: 1;
}

.chip-x:hover {
  color: var(--red);
}

.ss-input {
  width: 100%;
}

.dropdown {
  position: absolute;
  z-index: 20;
  top: 100%;
  left: 0;
  right: 0;
  margin-top: 4px;
  max-height: 280px;
  overflow-y: auto;
  background: var(--panel);
  border: 1px solid var(--border);
  border-radius: 4px;
  box-shadow: 0 6px 18px rgba(0, 0, 0, 0.35);
}

.option {
  display: flex;
  justify-content: space-between;
  align-items: center;
  width: 100%;
  text-align: left;
  background: none;
  border: none;
  border-radius: 0;
  padding: 7px 10px;
  cursor: pointer;
  font-size: 13px;
}

.option:hover {
  background: var(--panel-2);
}

.opt-sym {
  font-weight: 600;
}

.opt-label {
  font-size: 12px;
}

.ss-hint {
  padding: 8px 10px;
  font-size: 12px;
  color: var(--text-dim);
}
</style>
