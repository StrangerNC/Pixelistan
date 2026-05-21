<script lang="ts">
  export let block: { title: string; ownerUsername: string; url: string | null } | null = null;
  export let x = 0;
  export let y = 0;
</script>

{#if block}
  <div
    class="fixed z-50 glass rounded-lg px-3 py-2 text-sm pointer-events-none shadow-lg border border-accent-indigo/20"
    style="left: {x + 12}px; top: {y - 8}px; max-width: 200px;"
  >
    <p class="font-semibold text-white truncate">{block.title}</p>
    <p class="text-slate-400 text-xs">@{block.ownerUsername}</p>
    {#if block.url}
      <p class="text-accent-indigo text-xs truncate mt-0.5">{block.url}</p>
    {/if}
  </div>
{/if}
