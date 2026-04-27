<script setup lang="ts">
import { ref } from 'vue'
import { useBotStore } from '@/stores/bot'
import { useCredentialsStore } from '@/stores/credentials'
import { useSetupStore } from '@/stores/setup'

const credentials = useCredentialsStore()
const bot = useBotStore()
const setup = useSetupStore()

const step = ref<1 | 2 | 3 | 4>(1)
const apiKey = ref('')
const apiSecret = ref('')
const submitting = ref(false)
const localError = ref<string | null>(null)

const popular = [
  { symbol: 'BTCUSDT', name: 'Bitcoin' },
  { symbol: 'ETHUSDT', name: 'Ethereum' },
  { symbol: 'SOLUSDT', name: 'Solana' },
  { symbol: 'XRPUSDT', name: 'XRP' },
  { symbol: 'DOGEUSDT', name: 'Dogecoin' },
  { symbol: 'BNBUSDT', name: 'BNB' },
]
const picked = ref<Set<string>>(new Set(['BTCUSDT', 'ETHUSDT']))
function toggleSymbol(s: string) {
  if (picked.value.has(s)) picked.value.delete(s)
  else picked.value.add(s)
  picked.value = new Set(picked.value)
}

async function saveKeys() {
  localError.value = null
  if (!apiKey.value.trim() || !apiSecret.value.trim()) {
    localError.value = 'Both fields are required.'
    return
  }
  submitting.value = true
  try {
    await credentials.save({
      exchange: 'Bybit',
      label: 'practice',
      apiKey: apiKey.value.trim(),
      apiSecret: apiSecret.value.trim(),
      isTestnet: true,
    })
    apiKey.value = ''
    apiSecret.value = ''
    step.value = 4
  } catch (e) {
    localError.value = (e as Error).message
  } finally {
    submitting.value = false
  }
}

async function finish() {
  await bot.update({
    watchedSymbols: Array.from(picked.value),
    defaultSymbol: Array.from(picked.value)[0] ?? 'BTCUSDT',
  })
  await setup.refresh()
}
</script>

<template>
  <div class="overlay">
    <div class="modal">
      <div class="header">
        <span class="step-pill">Step {{ step }} of 4</span>
        <strong>Welcome to CryptoBot</strong>
      </div>

      <!-- Step 1: Welcome -->
      <section v-if="step === 1">
        <h1>Let's get you set up safely.</h1>
        <p>
          CryptoBot connects to Bybit so you can watch live prices and place orders.
          We'll start in <strong class="practice">Practice Mode</strong> — a free practice arena
          where no real money is at risk. You can switch to real money later from Settings.
        </p>
        <ul class="feature-list">
          <li>Live prices from real markets</li>
          <li>Practice keys are encrypted on your computer</li>
          <li>The trading bot is off until you turn it on</li>
        </ul>
        <div class="actions">
          <button class="primary big" @click="step = 2">Get started</button>
        </div>
      </section>

      <!-- Step 2: Practice keys explainer -->
      <section v-else-if="step === 2">
        <h1>Get your free practice keys from Bybit</h1>
        <ol class="instructions">
          <li>
            Open
            <a href="https://testnet.bybit.com" target="_blank" rel="noopener">
              testnet.bybit.com
            </a>
            and create a free practice account.
          </li>
          <li>
            Once signed in, go to <em>API Management</em> and click <em>Create New Key</em>.
          </li>
          <li>
            Pick <em>System-generated API key</em>, allow <strong>Read</strong> and
            <strong>Spot Trade</strong>, and disable withdrawals.
          </li>
          <li>Copy the API key and secret — you'll paste them next.</li>
        </ol>
        <p class="text-dim">
          These are <strong>practice</strong> keys. They cannot move real money even if leaked.
        </p>
        <div class="actions">
          <button @click="step = 1">Back</button>
          <button class="primary" @click="step = 3">I have my keys</button>
        </div>
      </section>

      <!-- Step 3: Paste keys -->
      <section v-else-if="step === 3">
        <h1>Paste your practice keys</h1>
        <p class="text-dim">
          We'll verify them with Bybit, then encrypt and save them on your computer.
        </p>
        <label>
          API key
          <input v-model="apiKey" type="text" autocomplete="off" placeholder="Paste API key" />
        </label>
        <label>
          API secret
          <input v-model="apiSecret" type="password" autocomplete="off" placeholder="Paste API secret" />
        </label>
        <div v-if="localError || credentials.error" class="error">{{ localError ?? credentials.error }}</div>
        <div class="actions">
          <button :disabled="submitting" @click="step = 2">Back</button>
          <button class="primary" :disabled="submitting" @click="saveKeys">
            {{ submitting ? 'Verifying with Bybit…' : 'Save & continue' }}
          </button>
        </div>
      </section>

      <!-- Step 4: Pick coins -->
      <section v-else>
        <h1>Pick a few coins to watch</h1>
        <p class="text-dim">You can change these any time from Settings.</p>
        <div class="coin-grid">
          <button
            v-for="c in popular"
            :key="c.symbol"
            type="button"
            class="coin-tile"
            :class="{ active: picked.has(c.symbol) }"
            @click="toggleSymbol(c.symbol)"
          >
            <strong>{{ c.name }}</strong>
            <span class="text-dim">{{ c.symbol }}</span>
          </button>
        </div>
        <div class="actions">
          <button @click="step = 3">Back</button>
          <button class="primary" :disabled="picked.size === 0" @click="finish">All done</button>
        </div>
      </section>
    </div>
  </div>
</template>

<style scoped>
.overlay {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.7);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
  padding: 24px;
}

.modal {
  background: var(--panel);
  border: 1px solid var(--border);
  border-radius: 10px;
  width: 100%;
  max-width: 540px;
  padding: 28px;
  box-shadow: 0 20px 60px rgba(0, 0, 0, 0.5);
}

.header {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 16px;
  font-size: 13px;
  color: var(--text-dim);
}

.step-pill {
  background: var(--panel-2);
  border: 1px solid var(--border);
  border-radius: 999px;
  padding: 3px 10px;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
}

h1 {
  font-size: 20px;
  margin: 0 0 12px;
}

p { color: var(--text); line-height: 1.55; }
.text-dim { color: var(--text-dim); }
.practice { color: var(--green); }

.feature-list {
  list-style: none;
  padding: 0;
  margin: 14px 0;
}
.feature-list li {
  padding: 6px 0 6px 24px;
  position: relative;
  color: var(--text-dim);
}
.feature-list li::before {
  content: "✓";
  position: absolute;
  left: 4px;
  color: var(--green);
  font-weight: 700;
}

.instructions {
  margin: 14px 0;
  padding-left: 20px;
  line-height: 1.6;
}
.instructions li { margin-bottom: 8px; }

label {
  display: flex;
  flex-direction: column;
  gap: 4px;
  margin-bottom: 12px;
  font-size: 13px;
  color: var(--text-dim);
}

.coin-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
  margin: 14px 0 6px;
}
.coin-tile {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 2px;
  padding: 10px 12px;
  text-align: left;
  border: 1px solid var(--border);
  background: var(--panel-2);
}
.coin-tile.active {
  border-color: var(--green);
  background: rgba(63, 185, 80, 0.1);
}

.actions {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
  margin-top: 16px;
}
.big { padding: 10px 22px; font-size: 14px; }
</style>
