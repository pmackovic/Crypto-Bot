<script setup lang="ts">
import { ref } from 'vue'
import { useCredentialsStore } from '@/stores/credentials'

const credentials = useCredentialsStore()

const label = ref('primary')
const apiKey = ref('')
const apiSecret = ref('')
const isTestnet = ref(true)
const submitting = ref(false)
const successMsg = ref<string | null>(null)

async function submit() {
  successMsg.value = null
  submitting.value = true
  try {
    await credentials.save({
      exchange: 'Bybit',
      label: label.value,
      apiKey: apiKey.value,
      apiSecret: apiSecret.value,
      isTestnet: isTestnet.value,
    })
    successMsg.value = 'Saved and verified.'
    apiKey.value = ''
    apiSecret.value = ''
  } catch {
    /* error already set in store */
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <form class="form" @submit.prevent="submit">
    <label>
      Label
      <input v-model="label" type="text" placeholder="primary" required />
    </label>
    <label>
      API key
      <input v-model="apiKey" type="text" autocomplete="off" required />
    </label>
    <label>
      API secret
      <input v-model="apiSecret" type="password" autocomplete="off" required />
    </label>
    <label class="checkbox">
      <input v-model="isTestnet" type="checkbox" />
      Testnet keys
    </label>

    <div v-if="credentials.error" class="error">{{ credentials.error }}</div>
    <div v-if="successMsg" class="success">{{ successMsg }}</div>

    <button type="submit" class="primary" :disabled="submitting">
      {{ submitting ? 'Verifying with Bybit…' : 'Save credentials' }}
    </button>
  </form>
</template>

<style scoped>
.form {
  display: flex;
  flex-direction: column;
  gap: 12px;
  max-width: 480px;
}

.checkbox {
  flex-direction: row;
  align-items: center;
  color: var(--text);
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
