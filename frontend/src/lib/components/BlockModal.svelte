<script lang="ts">
  import type { CanvasBlock } from '$lib/types/canvas.types';
  export let block: CanvasBlock | null = null;
  export let onClose: () => void = () => {};

  function handleBackdropClick(e: MouseEvent) {
    if (e.target === e.currentTarget) onClose();
  }

  function handleExternalLink() {
    if (block?.url) window.open(block.url, '_blank', 'noopener,noreferrer');
  }
</script>

{#if block}
  <!-- svelte-ignore a11y_no_static_element_interactions -->
  <!-- svelte-ignore a11y_click_events_have_key_events -->
  <div
    class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-sm"
    role="presentation"
    onclick={handleBackdropClick}
  >
    <div class="glass rounded-2xl p-6 max-w-sm w-full mx-4 space-y-4 border border-accent-indigo/30">
      {#if block.imageUrl}
        <img src={block.imageUrl} alt={block.title} class="w-full rounded-xl object-cover max-h-48" />
      {/if}
      <div>
        <h2 class="text-lg font-bold text-white">{block.title}</h2>
        <p class="text-sm text-slate-400">@{block.ownerUsername}</p>
        <p class="text-xs text-slate-500 mt-1">{block.width}×{block.height} px at ({block.x}, {block.y})</p>
      </div>
      <div class="flex gap-2">
        {#if block.url}
          <button
            onclick={handleExternalLink}
            class="flex-1 py-2 text-sm bg-accent-indigo hover:bg-accent-indigo/80 text-white rounded-lg transition-colors"
          >Visit →</button>
        {/if}
        <button
          onclick={onClose}
          class="flex-1 py-2 text-sm border border-border text-slate-400 hover:text-white rounded-lg transition-colors"
        >Close</button>
      </div>
    </div>
  </div>
{/if}
