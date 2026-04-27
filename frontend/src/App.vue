<script setup lang="ts">
import { onMounted } from 'vue'
import NavBar from '@/components/NavBar.vue'
import OnboardingWizard from '@/components/OnboardingWizard.vue'
import { useHealthStore } from '@/stores/health'
import { useSetupStore } from '@/stores/setup'

const health = useHealthStore()
const setup = useSetupStore()

onMounted(async () => {
  await Promise.all([health.refresh(), setup.refresh()])
})
</script>

<template>
  <div class="app-shell">
    <NavBar />
    <main class="content">
      <RouterView />
    </main>
    <OnboardingWizard v-if="setup.needsOnboarding" />
  </div>
</template>

<style scoped>
.app-shell {
  display: flex;
  flex-direction: column;
  min-height: 100vh;
}

.content {
  padding: 24px;
  max-width: 1400px;
  margin: 0 auto;
  width: 100%;
}
</style>
