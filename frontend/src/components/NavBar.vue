<script setup lang="ts">
import { useHealthStore } from '@/stores/health'
import EnvBadge from './EnvBadge.vue'

const health = useHealthStore()
</script>

<template>
  <nav class="navbar">
    <div class="brand">
      <span class="logo">⚡</span>
      <span>CryptoBot</span>
    </div>
    <div class="links">
      <RouterLink to="/">Home</RouterLink>
      <RouterLink to="/market">Live Prices</RouterLink>
      <RouterLink to="/trade">Buy &amp; Sell</RouterLink>
      <RouterLink to="/strategies">Trading Bot</RouterLink>
      <RouterLink to="/settings">Settings</RouterLink>
    </div>
    <div class="status">
      <EnvBadge :mode="health.mode" :reachable="health.reachable" />
    </div>
  </nav>
</template>

<style scoped>
.navbar {
  display: flex;
  align-items: center;
  gap: 24px;
  padding: 12px 24px;
  background: var(--panel);
  border-bottom: 1px solid var(--border);
  position: sticky;
  top: 0;
  z-index: 10;
}

.brand {
  display: flex;
  align-items: center;
  gap: 8px;
  font-weight: 700;
  font-size: 16px;
}

.logo {
  font-size: 20px;
}

.links {
  display: flex;
  gap: 18px;
  flex: 1;
}

.links a {
  color: var(--text-dim);
  font-size: 14px;
  padding: 4px 8px;
  border-radius: 4px;
}

.links a.router-link-active {
  color: var(--text);
  background: var(--panel-2);
}

.status {
  margin-left: auto;
}
</style>
