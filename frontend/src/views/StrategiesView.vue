<script setup lang="ts">
import { onMounted, reactive, ref, watch } from 'vue'
import { useBotStore } from '@/stores/bot'
import { useStrategiesStore } from '@/stores/strategies'
import Tooltip from '@/components/Tooltip.vue'
import type { StrategyView } from '@/types/domain'

const strategies = useStrategiesStore()
const bot = useBotStore()

// Per-strategy form values, keyed by strategy name then parameter key.
const forms = reactive<Record<string, Record<string, number>>>({})
const saved = ref<Record<string, boolean>>({})

function syncForms() {
  for (const s of strategies.items) {
    let parsed: Record<string, unknown> = {}
    try {
      parsed = JSON.parse(s.parametersJson || '{}')
    } catch {
      parsed = {}
    }
    const f: Record<string, number> = {}
    for (const p of s.parameters) {
      const raw = parsed[p.key]
      const n = typeof raw === 'string' ? Number(raw) : (raw as number)
      f[p.key] = Number.isFinite(n) ? (n as number) : p.default
    }
    forms[s.name] = f
  }
}

onMounted(async () => {
  await Promise.all([strategies.refresh(), bot.refresh()])
  syncForms()
})

watch(() => strategies.items, syncForms)

async function toggle(s: StrategyView) {
  await strategies.update(s.name, { enabled: !s.enabled })
}

function setParam(name: string, key: string, value: number) {
  if (!Number.isFinite(value)) return
  const f = forms[name] ?? (forms[name] = {})
  f[key] = value
}

async function save(s: StrategyView) {
  const f = forms[s.name] ?? {}
  const obj: Record<string, string> = {}
  for (const p of s.parameters) obj[p.key] = String(f[p.key] ?? p.default)
  await strategies.update(s.name, { parametersJson: JSON.stringify(obj) })
  saved.value[s.name] = true
  setTimeout(() => (saved.value[s.name] = false), 2000)
}

function unitLabel(unit: string): string {
  if (unit === 'quote') return 'in quote currency (e.g. USDT)'
  if (unit === 'min') return 'minutes'
  return unit
}

function signalClass(signal: string | null): string {
  if (signal === 'Buy') return 'text-green'
  if (signal === 'Sell') return 'text-red'
  return 'text-dim'
}

function formatTime(iso: string | null): string {
  if (!iso) return '—'
  const d = new Date(iso)
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleTimeString()
}
</script>

<template>
  <div>
    <div class="panel">
      <div class="row" style="justify-content: space-between">
        <h2 style="margin: 0">
          Trading Bot
          <Tooltip
            text="A strategy is a rule that watches each coin you follow and decides Buy, Sell, or do nothing — checked every few seconds. Enable the ones you want and set their options below."
          />
        </h2>
        <button @click="strategies.refresh()">Refresh</button>
      </div>
      <p class="text-dim" style="margin-top: 8px">
        Each strategy watches the coins in your watch-list and decides when to buy or sell. Turn on
        the ones you want and adjust their settings — no coding needed.
      </p>
      <div class="status-line" :class="bot.config?.isRunning ? 'live' : 'stopped'">
        <strong v-if="bot.config?.isRunning" class="text-green">● Bot is RUNNING</strong>
        <strong v-else class="text-dim">● Bot is STOPPED</strong>
        <span class="text-dim">
          <template v-if="bot.config?.isRunning">
            — enabled strategies can place real orders.
          </template>
          <template v-else>
            — strategies still run, but their decisions are only logged (safe dry-run). No orders
            are placed.
          </template>
          Change this with the Start/Stop switch in
          <RouterLink to="/settings">Settings</RouterLink>.
        </span>
      </div>
      <div v-if="strategies.error" class="error" style="margin-top: 8px">
        {{ strategies.error }}
      </div>
    </div>

    <div v-for="s in strategies.items" :key="s.name" class="panel">
      <div class="row" style="justify-content: space-between; align-items: flex-start">
        <div>
          <strong style="font-size: 16px">{{ s.title }}</strong>
          <span v-if="s.enabled" class="badge on">enabled</span>
          <span v-else class="badge off">disabled</span>
          <p class="text-dim" style="margin: 4px 0 0; font-size: 13px; max-width: 60ch">
            {{ s.description }}
          </p>
        </div>
        <button @click="toggle(s)" :class="{ primary: !s.enabled, danger: s.enabled }">
          {{ s.enabled ? 'Turn off' : 'Turn on' }}
        </button>
      </div>

      <div class="meta">
        <span class="text-dim">Last checked:</span>
        <span>{{ formatTime(s.lastEvaluatedUtc) }}</span>
        <span class="text-dim">Last decision:</span>
        <span :class="signalClass(s.lastSignal)">{{ s.lastSignal ?? '—' }}</span>
      </div>

      <template v-if="s.parameters.length && forms[s.name]">
        <div class="params">
          <label v-for="p in s.parameters" :key="p.key">
            <span class="row" style="gap: 4px; align-items: center">
              {{ p.label }}
              <Tooltip :text="p.help" />
            </span>
            <div class="row" style="gap: 6px; align-items: center">
              <input
                type="number"
                :value="forms[s.name]?.[p.key]"
                :min="p.min"
                :max="p.max"
                :step="p.step"
                @input="setParam(s.name, p.key, ($event.target as HTMLInputElement).valueAsNumber)"
              />
              <span class="text-dim unit">{{ unitLabel(p.unit) }}</span>
            </div>
          </label>
        </div>
        <div class="row" style="align-items: center; gap: 10px">
          <button class="primary" @click="save(s)">Save settings</button>
          <span v-if="saved[s.name]" class="text-green" style="font-size: 13px">Saved ✓</span>
        </div>
      </template>
      <p v-else class="text-dim" style="font-size: 13px">
        This strategy has no settings to adjust.
      </p>

      <details v-if="s.parameters.length" class="advanced">
        <summary class="text-dim">Advanced: raw configuration (JSON)</summary>
        <pre class="json">{{ s.parametersJson }}</pre>
      </details>
    </div>
  </div>
</template>

<style scoped>
.status-line {
  margin-top: 10px;
  padding: 8px 12px;
  border-radius: 4px;
  font-size: 13px;
  border: 1px solid var(--border);
}
.status-line.live {
  border-color: var(--green);
  background: rgba(63, 185, 80, 0.08);
}
.status-line.stopped {
  background: var(--panel-2);
}

.badge {
  margin-left: 8px;
  font-size: 11px;
  padding: 2px 8px;
  border-radius: 999px;
  vertical-align: middle;
}
.badge.on {
  color: var(--green);
  border: 1px solid var(--green);
}
.badge.off {
  color: var(--text-dim);
  border: 1px solid var(--border);
}

.meta {
  display: grid;
  grid-template-columns: max-content 1fr max-content 1fr;
  gap: 8px 16px;
  font-size: 13px;
  margin: 12px 0;
}

.params {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px 16px;
  margin-bottom: 12px;
}

.params input {
  width: 110px;
}

.unit {
  font-size: 12px;
}

.advanced {
  margin-top: 12px;
}
.advanced summary {
  cursor: pointer;
  font-size: 12px;
}
.json {
  margin: 8px 0 0;
  padding: 8px 10px;
  background: var(--panel-2);
  border: 1px solid var(--border);
  border-radius: 4px;
  font-size: 12px;
  overflow-x: auto;
}
</style>
