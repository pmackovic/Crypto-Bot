<script setup lang="ts">
import type { Balance } from '@/types/domain'

defineProps<{ balances: Balance[] }>()

function fmt(n: number): string {
  return n.toLocaleString(undefined, { maximumFractionDigits: 8 })
}
</script>

<template>
  <table v-if="balances.length">
    <thead>
      <tr>
        <th>Asset</th>
        <th>Total</th>
        <th>Available</th>
        <th>Locked</th>
      </tr>
    </thead>
    <tbody>
      <tr v-for="b in balances" :key="b.asset">
        <td><strong>{{ b.asset }}</strong></td>
        <td>{{ fmt(b.total) }}</td>
        <td>{{ fmt(b.available) }}</td>
        <td>{{ fmt(b.locked) }}</td>
      </tr>
    </tbody>
  </table>
  <div v-else class="text-dim">No balances to display.</div>
</template>
