<script lang="ts">
  import { onMount, onDestroy } from 'svelte';
  import { CanvasEngine } from '$lib/canvas/CanvasEngine';
  import { canvasStore } from '$lib/stores/canvas.store';
  import { purchaseStore } from '$lib/stores/purchase.store';
  import { pixelService } from '$lib/services/pixel.service';
  import type { CanvasBlock, SelectionRect } from '$lib/types/canvas.types';

  export let onHover: (block: CanvasBlock | null, x: number, y: number) => void = () => {};
  export let onBlockClick: (block: CanvasBlock) => void = () => {};
  export let selectionMode = false;

  let canvasEl: HTMLCanvasElement;
  let engine: CanvasEngine | null = null;
  let prevSelectionMode = false;

  $: if (engine) {
    if (selectionMode && !prevSelectionMode) {
      prevSelectionMode = true;
      engine.enableSelection((rect) => handleSelection(rect));
    } else if (!selectionMode && prevSelectionMode) {
      prevSelectionMode = false;
      engine.disableSelection();
    }
  }

  async function handleSelection(rect: SelectionRect) {
    const validation = await pixelService.validate(rect.x, rect.y, rect.width, rect.height);
    if (validation.isAvailable) {
      purchaseStore.setSelection(rect, validation.price);
    } else {
      purchaseStore.setError(validation.conflictReason ?? 'Area not available');
    }
  }

  onMount(() => {
    engine = new CanvasEngine(canvasEl, {
      onHover,
      onBlockClick,
      onSelect: () => {},
      onViewportChange: (bounds) => canvasStore.setViewport(bounds),
    });
    engine.centerCanvas();
  });

  onDestroy(() => engine?.destroy());
</script>

<canvas bind:this={canvasEl} class="w-full h-full block"></canvas>
