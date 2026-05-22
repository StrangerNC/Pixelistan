<script lang="ts">
  import { purchaseStore } from '$lib/stores/purchase.store';
  import { uploadService } from '$lib/services/upload.service';
  import { pixelService } from '$lib/services/pixel.service';
  import { isAuthenticated } from '$lib/stores/auth.store';
  import { goto } from '$app/navigation';

  let fileInput: HTMLInputElement;
  let uploading = false;
  let purchasing = false;

  // Local copies for form inputs — synced from store when entering details step
  let localTitle = '';
  let localUrl = '';

  $: if ($purchaseStore.step === 'details') {
    localTitle = $purchaseStore.title;
    localUrl = $purchaseStore.url;
  }

  async function handleFileUpload(e: Event) {
    const file = (e.target as HTMLInputElement).files?.[0];
    if (!file) return;
    uploading = true;
    try {
      const result = await uploadService.upload(file);
      purchaseStore.setUpload(result.uploadId, result.url);
    } catch (err: unknown) {
      purchaseStore.setError(err instanceof Error ? err.message : 'Upload failed');
    } finally {
      uploading = false;
    }
  }

  async function handlePurchase() {
    if (purchasing) return;
    const { selection, uploadId, title } = $purchaseStore;
    if (!selection || !uploadId || !title) return;
    purchasing = true;
    try {
      await pixelService.purchase(
        selection.x, selection.y, selection.width, selection.height,
        title, $purchaseStore.url || null, uploadId
      );
      purchaseStore.setSuccess();
    } catch (err: unknown) {
      purchaseStore.setError(err instanceof Error ? err.message : 'Purchase failed');
    } finally {
      purchasing = false;
    }
  }

  function goBackToDetails() {
    const { selection, price } = $purchaseStore;
    if (selection && price !== null) purchaseStore.setSelection(selection, price);
  }
</script>

{#if $purchaseStore.step === 'idle'}
  <div class="text-center space-y-4">
    <p class="text-slate-400">Select an area on the canvas to start</p>
    <button
      on:click={() => { if (!$isAuthenticated) { void goto('/auth/login?returnTo=/buy'); } else { purchaseStore.startSelection(); } }}
      class="px-6 py-3 bg-gradient-to-r from-accent-indigo to-accent-violet text-white font-semibold rounded-xl hover:opacity-90 transition-opacity"
    >Select Area on Canvas</button>
  </div>

{:else if $purchaseStore.step === 'selecting'}
  <div class="text-center space-y-3">
    <div class="inline-block w-3 h-3 bg-accent-indigo rounded-full animate-pulse"></div>
    <p class="text-white font-medium">Drag on the canvas to select your area</p>
    <p class="text-slate-400 text-sm">Snap to 10px grid · Green = available · Red = taken</p>
    <button on:click={() => purchaseStore.reset()} class="text-sm text-slate-500 hover:text-slate-300">Cancel</button>
  </div>

{:else if $purchaseStore.step === 'details'}
  <div class="space-y-4">
    <div class="glass rounded-xl p-3 text-sm">
      <p class="text-slate-400">Selected: <span class="text-white">{$purchaseStore.selection?.width}×{$purchaseStore.selection?.height}px</span>
      at <span class="text-white">({$purchaseStore.selection?.x}, {$purchaseStore.selection?.y})</span></p>
      <p class="text-accent-indigo font-semibold text-lg mt-1">₽{($purchaseStore.price ?? 0).toFixed(2)}</p>
    </div>

    <div>
      <label for="pw-title" class="block text-sm text-slate-400 mb-1">Title *</label>
      <input id="pw-title" bind:value={localTitle} type="text" maxlength="100" required
        class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo" />
    </div>

    <div>
      <label for="pw-link" class="block text-sm text-slate-400 mb-1">Link (optional)</label>
      <input id="pw-link" bind:value={localUrl} type="url"
        class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo" />
    </div>

    <div>
      <label for="pw-image" class="block text-sm text-slate-400 mb-1">Image * (max 5MB, JPG/PNG/WebP)</label>
      <input id="pw-image" bind:this={fileInput} type="file" accept="image/jpeg,image/png,image/webp" on:change={handleFileUpload} class="sr-only" />
      {#if $purchaseStore.uploadUrl}
        <div class="flex items-center gap-3">
          <img src={$purchaseStore.uploadUrl} alt="Preview" class="w-16 h-16 rounded-lg object-cover border border-border" />
          <button on:click={() => fileInput.click()} class="text-sm text-accent-indigo hover:underline">Change</button>
        </div>
      {:else}
        <button
          on:click={() => fileInput.click()}
          disabled={uploading}
          class="w-full py-8 border-2 border-dashed border-border rounded-xl text-slate-400 hover:border-accent-indigo/50 hover:text-slate-300 transition-colors text-sm"
        >{uploading ? 'Uploading...' : 'Click to upload image'}</button>
      {/if}
    </div>

    {#if $purchaseStore.error}
      <p role="alert" class="text-red-400 text-sm">{$purchaseStore.error}</p>
    {/if}

    <div class="flex gap-2">
      <button on:click={() => purchaseStore.reset()} class="flex-1 py-2 border border-border text-slate-400 rounded-lg text-sm hover:text-white transition-colors">Back</button>
      <button
        on:click={() => { if (localTitle && $purchaseStore.uploadId) purchaseStore.setDetails(localTitle, localUrl); }}
        disabled={!localTitle || !$purchaseStore.uploadId || uploading}
        class="flex-1 py-2 bg-accent-indigo hover:bg-accent-indigo/80 disabled:opacity-50 text-white rounded-lg text-sm font-medium transition-colors"
      >Continue →</button>
    </div>
  </div>

{:else if $purchaseStore.step === 'confirming'}
  <div class="space-y-4">
    <h3 class="font-semibold text-white">Confirm Purchase</h3>
    <div class="glass rounded-xl p-4 space-y-2 text-sm">
      {#if $purchaseStore.uploadUrl}
        <img src={$purchaseStore.uploadUrl} alt="Preview" class="w-full rounded-lg object-cover max-h-32 mb-3" />
      {/if}
      <p><span class="text-slate-400">Title:</span> <span class="text-white">{$purchaseStore.title}</span></p>
      {#if $purchaseStore.url}<p><span class="text-slate-400">Link:</span> <span class="text-accent-indigo truncate">{$purchaseStore.url}</span></p>{/if}
      <p><span class="text-slate-400">Size:</span> <span class="text-white">{$purchaseStore.selection?.width}×{$purchaseStore.selection?.height}px</span></p>
      <p class="text-lg font-bold text-accent-indigo">₽{($purchaseStore.price ?? 0).toFixed(2)}</p>
    </div>

    {#if $purchaseStore.error}
      <p role="alert" class="text-red-400 text-sm">{$purchaseStore.error}</p>
    {/if}

    <div class="flex gap-2">
      <button on:click={goBackToDetails} class="flex-1 py-2 border border-border text-slate-400 rounded-lg text-sm hover:text-white">Back</button>
      <button
        on:click={handlePurchase}
        disabled={purchasing}
        class="flex-1 py-2.5 bg-gradient-to-r from-accent-indigo to-accent-violet disabled:opacity-50 text-white rounded-lg text-sm font-semibold hover:opacity-90 transition-opacity"
      >{purchasing ? 'Processing...' : 'Pay ₽' + ($purchaseStore.price ?? 0).toFixed(2)}</button>
    </div>
  </div>

{:else if $purchaseStore.step === 'success'}
  <div class="text-center space-y-4 py-4">
    <div class="text-5xl">🎉</div>
    <h3 class="text-xl font-bold text-white">Purchase Complete!</h3>
    <p class="text-slate-400 text-sm">Your block will appear on the canvas after moderation (usually instant).</p>
    <div class="flex gap-2">
      <button on:click={() => purchaseStore.reset()} class="flex-1 py-2 border border-border text-slate-400 rounded-lg text-sm hover:text-white">Buy More</button>
      <a href="/" class="flex-1 py-2 text-center bg-accent-indigo text-white rounded-lg text-sm font-medium hover:bg-accent-indigo/80">View Canvas</a>
    </div>
  </div>
{/if}
