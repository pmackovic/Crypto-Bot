<script setup lang="ts">
import { computed } from 'vue'

const props = defineProps<{ mode: string; reachable: boolean }>()

const isLive = computed(() => props.mode.toLowerCase() === 'live')
const label = computed(() => (isLive.value ? 'LIVE TRADING' : 'PRACTICE MODE'))
</script>

<template>
  <span
    class="badge"
    :class="{ live: isLive, practice: !isLive, offline: !reachable }"
  >
    <span class="dot" />
    {{ label }}
    <span v-if="!reachable" class="suffix">· offline</span>
  </span>
</template>

<style scoped>
.badge {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 4px 10px;
  border-radius: 12px;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
  border: 1px solid;
}

.badge.practice {
  background: rgba(63, 185, 80, 0.12);
  border-color: var(--green);
  color: var(--green);
}

.badge.live {
  background: rgba(248, 81, 73, 0.12);
  border-color: var(--red);
  color: var(--red);
}

.badge.offline {
  background: rgba(139, 148, 158, 0.12);
  border-color: var(--text-dim);
  color: var(--text-dim);
}

.dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: currentColor;
}

.suffix {
  font-weight: 400;
  opacity: 0.85;
}
</style>
