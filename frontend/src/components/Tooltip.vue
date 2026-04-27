<script setup lang="ts">
defineProps<{ text: string }>()
</script>

<template>
  <span class="tip">
    <span class="icon" tabindex="0">?</span>
    <span class="bubble">{{ text }}</span>
  </span>
</template>

<style scoped>
.tip {
  display: inline-flex;
  position: relative;
  margin-left: 4px;
}

.icon {
  width: 16px;
  height: 16px;
  border-radius: 50%;
  background: var(--panel-2);
  border: 1px solid var(--border);
  color: var(--text-dim);
  font-size: 11px;
  font-weight: 700;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: help;
  user-select: none;
}

.bubble {
  visibility: hidden;
  opacity: 0;
  position: absolute;
  bottom: calc(100% + 6px);
  left: 50%;
  transform: translateX(-50%);
  background: #0d1117;
  color: var(--text);
  border: 1px solid var(--border);
  border-radius: 6px;
  padding: 8px 10px;
  font-size: 12px;
  font-weight: 400;
  line-height: 1.4;
  width: max-content;
  max-width: 260px;
  z-index: 100;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.5);
  transition: opacity 0.12s;
  pointer-events: none;
  white-space: normal;
}

.tip:hover .bubble,
.icon:focus + .bubble {
  visibility: visible;
  opacity: 1;
}
</style>
