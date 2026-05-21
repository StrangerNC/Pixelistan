<script lang="ts">
  import { realtimeStore } from '$lib/stores/realtime.store';
  import { onMount, onDestroy } from 'svelte';
  import { apiClient } from '$lib/services/api.client';
  import type { Stats } from '$lib/types/api.types';

  let statsError = false;
  let destroyed = false;

  onDestroy(() => { destroyed = true; });

  onMount(async () => {
    try {
      const stats = await apiClient.get<Stats>('/api/v1/admin/stats');
      if (!destroyed) realtimeStore.updateStats(stats);
    } catch {
      if (!destroyed) statsError = true;
    }
  });
</script>

<div class="glass rounded-xl p-4 space-y-3 min-w-[180px]">
  <h3 class="text-xs font-semibold text-slate-400 uppercase tracking-wider">Live Stats</h3>
  {#if statsError}
    <p class="text-slate-500 text-sm">Stats unavailable</p>
  {:else if $realtimeStore.stats}
    <div class="space-y-2">
      <div>
        <p class="text-2xl font-bold text-accent-indigo">{$realtimeStore.stats.totalBlocksSold}</p>
        <p class="text-xs text-slate-400">blocks sold</p>
      </div>
      <div>
        <p class="text-2xl font-bold text-accent-violet">{$realtimeStore.stats.totalPixelsSold.toLocaleString()}</p>
        <p class="text-xs text-slate-400">pixels claimed</p>
      </div>
    </div>
  {:else}
    <p class="text-slate-500 text-sm">Loading...</p>
  {/if}
</div>
