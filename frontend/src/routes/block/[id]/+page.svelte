<script lang="ts">
  import type { PageData } from './$types';
  export let data: PageData;
  const { block } = data;
</script>

<svelte:head>
  {#if block}
    <title>{block.title} — Pixelistan</title>
    <meta name="description" content="Pixel block owned by @{block.ownerUsername} on Pixelistan" />
    <meta property="og:title" content={block.title} />
    <meta property="og:description" content="Pixel block on Pixelistan — {block.width}×{block.height}px" />
    {#if block.imageUrl}<meta property="og:image" content={block.imageUrl} />{/if}
  {/if}
</svelte:head>

<div class="max-w-lg mx-auto px-4 py-16">
  {#if block}
    <div class="glass rounded-2xl overflow-hidden border border-accent-indigo/20">
      {#if block.imageUrl}
        <img src={block.imageUrl} alt={block.title} class="w-full aspect-square object-cover" />
      {/if}
      <div class="p-6 space-y-4">
        <div>
          <h1 class="text-2xl font-bold text-white">{block.title}</h1>
          <p class="text-slate-400">@{block.ownerUsername}</p>
        </div>
        <div class="grid grid-cols-2 gap-3 text-sm">
          <div class="bg-surface rounded-lg p-3">
            <p class="text-slate-400">Size</p>
            <p class="text-white font-medium">{block.width}×{block.height}px</p>
          </div>
          <div class="bg-surface rounded-lg p-3">
            <p class="text-slate-400">Position</p>
            <p class="text-white font-medium">({block.x}, {block.y})</p>
          </div>
          <div class="bg-surface rounded-lg p-3">
            <p class="text-slate-400">Views</p>
            <p class="text-white font-medium">{block.views}</p>
          </div>
          <div class="bg-surface rounded-lg p-3">
            <p class="text-slate-400">Purchased</p>
            <p class="text-white font-medium">{new Date(block.createdAt).toLocaleDateString('ru-RU')}</p>
          </div>
        </div>
        {#if block.url}
          <a
            href={block.url}
            target="_blank"
            rel="noopener noreferrer"
            class="block w-full py-2.5 text-center bg-accent-indigo hover:bg-accent-indigo/80 text-white font-medium rounded-xl transition-colors"
          >Visit {block.url} →</a>
        {/if}
        <a href="/" class="block text-center text-sm text-slate-400 hover:text-slate-300">← Back to canvas</a>
      </div>
    </div>
  {:else}
    <p class="text-center text-slate-400">Block not found.</p>
  {/if}
</div>
