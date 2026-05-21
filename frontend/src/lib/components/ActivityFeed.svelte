<script lang="ts">
  import { realtimeStore } from '$lib/stores/realtime.store';
</script>

<div class="glass rounded-xl p-4 space-y-2 max-h-64 overflow-y-auto min-w-[220px]">
  <h3 class="text-xs font-semibold text-slate-400 uppercase tracking-wider">Recent Purchases</h3>
  {#each $realtimeStore.recentPurchases as block (block.id)}
    <div class="flex items-center gap-2 py-1 border-b border-border/50">
      {#if block.imageUrl}
        <img src={block.imageUrl} alt={block.title} class="w-8 h-8 rounded object-cover" />
      {:else}
        <div class="w-8 h-8 rounded bg-accent-indigo/20"></div>
      {/if}
      <div class="min-w-0">
        <p class="text-xs text-white truncate">{block.title}</p>
        <p class="text-xs text-slate-400">@{block.ownerUsername}</p>
      </div>
    </div>
  {:else}
    <p class="text-slate-500 text-xs">No purchases yet</p>
  {/each}
</div>
