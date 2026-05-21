<script lang="ts">
  import Canvas from '$lib/components/Canvas.svelte';
  import BlockTooltip from '$lib/components/BlockTooltip.svelte';
  import BlockModal from '$lib/components/BlockModal.svelte';
  import StatsPanel from '$lib/components/StatsPanel.svelte';
  import ActivityFeed from '$lib/components/ActivityFeed.svelte';
  import type { CanvasBlock } from '$lib/types/canvas.types';

  let hoveredBlock: CanvasBlock | null = null;
  let tooltipX = 0;
  let tooltipY = 0;
  let selectedBlock: CanvasBlock | null = null;

  function handleHover(block: CanvasBlock | null, x: number, y: number) {
    hoveredBlock = block;
    tooltipX = x;
    tooltipY = y;
  }
</script>

<svelte:head>
  <title>Pixelistan — Buy your pixel on the internet</title>
  <meta name="description" content="Own a piece of internet history. Buy pixels on the world's collaborative canvas." />
</svelte:head>

<div class="fixed inset-0 top-14 flex">
  <div class="flex-1 relative">
    <Canvas
      onHover={handleHover}
      onBlockClick={(b) => (selectedBlock = b)}
    />
    <div class="absolute inset-0 pointer-events-none"
      style="background-image: radial-gradient(circle at 50% 0%, rgba(99,102,241,0.08) 0%, transparent 60%);"></div>
  </div>

  <div class="hidden lg:flex flex-col gap-4 p-4 w-64 overflow-y-auto border-l border-border/40">
    <div class="space-y-2">
      <h1 class="text-xl font-bold text-white">Pixelistan</h1>
      <p class="text-xs text-slate-400">Own a piece of the internet. 1000×1000 pixels. Forever.</p>
      <a
        href="/buy"
        class="block w-full py-2 text-center text-sm font-semibold bg-gradient-to-r from-accent-indigo to-accent-violet text-white rounded-lg hover:opacity-90 transition-opacity"
      >Buy Pixels →</a>
    </div>
    <StatsPanel />
    <ActivityFeed />
  </div>
</div>

<div class="lg:hidden fixed bottom-4 right-4 z-40">
  <a
    href="/buy"
    class="px-5 py-3 text-sm font-semibold bg-gradient-to-r from-accent-indigo to-accent-violet text-white rounded-full shadow-lg hover:opacity-90 transition-opacity"
  >Buy Pixels →</a>
</div>

<BlockTooltip block={hoveredBlock} x={tooltipX} y={tooltipY} />
<BlockModal block={selectedBlock} onClose={() => (selectedBlock = null)} />
