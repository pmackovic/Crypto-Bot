<script setup lang="ts">
import { ref } from 'vue'
import { useSetupStore } from '@/stores/setup'

const setup = useSetupStore()

const showModal = ref(false)
const direction = ref<'toLive' | 'toPractice'>('toLive')
const confirmed = ref(false)
const submitting = ref(false)
const localError = ref<string | null>(null)

function open(next: 'toLive' | 'toPractice') {
  direction.value = next
  confirmed.value = next === 'toPractice'
  localError.value = null
  showModal.value = true
}

function close() {
  showModal.value = false
  confirmed.value = false
  localError.value = null
}

async function confirm() {
  localError.value = null
  if (direction.value === 'toLive' && !confirmed.value) {
    localError.value = 'Please confirm before switching to Live Trading.'
    return
  }
  submitting.value = true
  const ok = await setup.changeMode(direction.value === 'toLive' ? 'Live' : 'Practice', confirmed.value)
  submitting.value = false
  if (ok) close()
  else localError.value = setup.error
}
</script>

<template>
  <div>
    <div class="row" style="justify-content: space-between; align-items: center; gap: 12px">
      <div>
        <strong>Trading mode:</strong>
        <span :class="setup.isLive ? 'text-red' : 'text-green'" style="margin-left: 6px; font-weight: 700">
          {{ setup.isLive ? 'LIVE TRADING' : 'PRACTICE MODE' }}
        </span>
        <p class="text-dim" style="margin: 4px 0 0; font-size: 12px">
          <span v-if="setup.isLive">Real money is at stake. Orders execute on the live Bybit market.</span>
          <span v-else>No real money at risk. Orders execute on Bybit's free practice arena.</span>
        </p>
      </div>
      <div>
        <button v-if="!setup.isLive" class="danger" @click="open('toLive')">Switch to Live Trading</button>
        <button v-else class="primary" @click="open('toPractice')">Switch back to Practice</button>
      </div>
    </div>

    <div v-if="showModal" class="overlay" @click.self="close">
      <div class="modal">
        <h2 v-if="direction === 'toLive'" class="warn">Switch to Live Trading?</h2>
        <h2 v-else>Switch back to Practice?</h2>

        <template v-if="direction === 'toLive'">
          <p>
            You're about to switch CryptoBot to <strong class="text-red">Live Trading</strong>.
            From this point on, every order — including any placed by an enabled strategy —
            will use <strong>real money</strong> on the live Bybit market.
          </p>
          <p v-if="!setup.hasLive" class="error">
            You don't have Live Trading credentials saved yet. Add a non-testnet API key/secret in
            Settings → "Bybit API Credentials" with the "Testnet keys" checkbox unchecked, then
            try again.
          </p>
          <label class="checkbox">
            <input v-model="confirmed" type="checkbox" :disabled="!setup.hasLive" />
            I understand I'm using real money. Orders may result in real losses.
          </label>
        </template>
        <template v-else>
          <p>
            Switch CryptoBot back to <strong class="text-green">Practice Mode</strong>?
            Your live keys remain saved — you can switch back any time.
          </p>
        </template>

        <div v-if="localError" class="error">{{ localError }}</div>

        <div class="actions">
          <button :disabled="submitting" @click="close">Cancel</button>
          <button
            :class="direction === 'toLive' ? 'danger' : 'primary'"
            :disabled="submitting || (direction === 'toLive' && (!confirmed || !setup.hasLive))"
            @click="confirm"
          >
            {{ submitting ? 'Switching…' : direction === 'toLive' ? 'Switch to Live Trading' : 'Switch to Practice' }}
          </button>
        </div>
      </div>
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
  z-index: 1100;
  padding: 24px;
}

.modal {
  background: var(--panel);
  border: 1px solid var(--border);
  border-radius: 10px;
  width: 100%;
  max-width: 480px;
  padding: 24px;
}

h2 {
  margin: 0 0 12px;
  font-size: 18px;
}

h2.warn {
  color: var(--red);
}

p {
  line-height: 1.5;
}

.checkbox {
  display: flex;
  flex-direction: row;
  align-items: flex-start;
  gap: 8px;
  margin: 12px 0;
  font-size: 13px;
}

.actions {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
  margin-top: 16px;
}
</style>
