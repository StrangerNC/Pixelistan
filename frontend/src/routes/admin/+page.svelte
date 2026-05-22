<script lang="ts">
  import { onMount } from 'svelte';
  import { currentUser, isAuthenticated } from '$lib/stores/auth.store';
  import { apiClient } from '$lib/services/api.client';
  import { goto } from '$app/navigation';
  import BlockCard from '$lib/components/admin/BlockCard.svelte';
  import type { PixelBlock, Stats } from '$lib/types/api.types';

  let blocks: PixelBlock[] = [];
  let stats: Stats | null = null;
  let filter = 'pending';
  let prevFilter = 'pending';
  let loading = true;
  let blocksError = '';

  async function loadBlocks() {
    loading = true;
    blocksError = '';
    try {
      blocks = await apiClient.get<PixelBlock[]>(`/api/v1/admin/pixels?status=${filter}&page=1&pageSize=50`);
    } catch (e: unknown) {
      blocksError = e instanceof Error ? e.message : 'Failed to load blocks';
    } finally {
      loading = false;
    }
  }

  async function loadStats() {
    try {
      stats = await apiClient.get<Stats>('/api/v1/admin/stats');
    } catch {
      // stats are non-critical, silently skip
    }
  }

  onMount(() => {
    if (!$isAuthenticated || $currentUser?.role !== 'Admin') {
      void goto('/');
      return;
    }
    loadBlocks();
    loadStats();
  });

  // Re-load only on filter changes after initial mount (not on mount itself)
  $: if (filter !== prevFilter) { prevFilter = filter; loadBlocks(); }
</script>

<svelte:head><title>Admin — Pixelistan</title></svelte:head>

<div class="max-w-6xl mx-auto px-4 py-8">
  <h1 class="text-2xl font-bold text-white mb-6">Admin Panel</h1>

  {#if stats}
    <div class="grid grid-cols-2 sm:grid-cols-4 gap-4 mb-8">
      <div class="glass rounded-xl p-4">
        <p class="text-2xl font-bold text-accent-indigo">{stats.totalBlocksSold}</p>
        <p class="text-xs text-slate-400">Blocks sold</p>
      </div>
      <div class="glass rounded-xl p-4">
        <p class="text-2xl font-bold text-accent-violet">{stats.totalPixelsSold.toLocaleString()}</p>
        <p class="text-xs text-slate-400">Pixels claimed</p>
      </div>
    </div>
  {/if}

  <div class="flex gap-2 mb-6">
    {#each ['pending', 'active', 'rejected'] as f}
      <button
        on:click={() => (filter = f)}
        class="px-4 py-1.5 text-sm rounded-lg border transition-colors capitalize"
        class:border-accent-indigo={filter === f}
        class:text-accent-indigo={filter === f}
        class:border-border={filter !== f}
        class:text-slate-400={filter !== f}
      >{f}</button>
    {/each}
  </div>

  {#if loading}
    <p class="text-slate-400">Loading...</p>
  {:else if blocksError}
    <p role="alert" class="text-red-400">{blocksError}</p>
  {:else if blocks.length === 0}
    <p class="text-slate-400">No blocks with status "{filter}"</p>
  {:else}
    <div class="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-5 gap-4">
      {#each blocks as block (block.id)}
        <BlockCard {block} onModerate={loadBlocks} />
      {/each}
    </div>
  {/if}
</div>
