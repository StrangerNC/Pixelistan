<script lang="ts">
  import { apiClient } from '$lib/services/api.client';
  import type { PixelBlock } from '$lib/types/api.types';

  export let block: PixelBlock;
  export let onModerate: () => void = () => {};

  let loading = false;

  async function moderate(action: 'approve' | 'reject') {
    if (loading) return;
    loading = true;
    try {
      await apiClient.patch(`/api/v1/admin/pixels/${block.id}/moderate`, { action });
      onModerate();
    } finally {
      loading = false;
    }
  }
</script>

<div class="glass rounded-xl overflow-hidden border border-border/40">
  {#if block.imageUrl}
    <img src={block.imageUrl} alt={block.title} class="w-full h-32 object-cover" />
  {:else}
    <div class="w-full h-32 bg-surface flex items-center justify-center text-slate-500 text-xs">{block.width}×{block.height}</div>
  {/if}
  <div class="p-3 space-y-2">
    <p class="text-sm text-white font-medium truncate">{block.title}</p>
    <p class="text-xs text-slate-400">@{block.ownerUsername}</p>
    {#if block.url}<p class="text-xs text-accent-indigo truncate">{block.url}</p>{/if}
    <p class="text-xs text-slate-500">{block.width}×{block.height} at ({block.x},{block.y})</p>
    {#if block.status === 'PendingModeration'}
      <div class="flex gap-1.5">
        <button
          on:click={() => moderate('approve')}
          disabled={loading}
          class="flex-1 py-1.5 text-xs bg-green-600 hover:bg-green-500 disabled:opacity-50 text-white rounded-lg transition-colors"
        >Approve</button>
        <button
          on:click={() => moderate('reject')}
          disabled={loading}
          class="flex-1 py-1.5 text-xs bg-red-600 hover:bg-red-500 disabled:opacity-50 text-white rounded-lg transition-colors"
        >Reject</button>
      </div>
    {:else}
      <span class="inline-block text-xs px-2 py-0.5 rounded-full text-white"
        class:bg-green-500={block.status === 'Active'}
        class:bg-red-500={block.status === 'Rejected'}
        class:bg-slate-500={block.status !== 'Active' && block.status !== 'Rejected'}
      >{block.status}</span>
    {/if}
  </div>
</div>
