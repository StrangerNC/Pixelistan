<script lang="ts">
  import Canvas from '$lib/components/Canvas.svelte';
  import PurchaseWizard from '$lib/components/PurchaseWizard.svelte';
  import { purchaseStore } from '$lib/stores/purchase.store';

  $: selectionMode = $purchaseStore.step === 'selecting';
</script>

<svelte:head><title>Buy Pixels — Pixelistan</title></svelte:head>

<div class="fixed inset-0 top-14 flex">
  <div class="flex-1 relative">
    <Canvas {selectionMode} />
  </div>

  <div class="w-80 border-l border-border/40 overflow-y-auto">
    <div class="p-6">
      <h1 class="text-xl font-bold text-white mb-1">Buy Pixels</h1>
      <p class="text-slate-400 text-sm mb-6">Select your area and claim your spot</p>
      <PurchaseWizard />
    </div>
  </div>
</div>
