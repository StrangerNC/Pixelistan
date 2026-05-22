<script lang="ts">
  import { onMount } from 'svelte';
  import { currentUser, isAuthenticated } from '$lib/stores/auth.store';
  import { apiClient } from '$lib/services/api.client';
  import { goto } from '$app/navigation';
  import type { PixelBlock } from '$lib/types/api.types';

  let blocks: PixelBlock[] = [];
  let loading = true;
  let error = '';

  onMount(async () => {
    if (!$isAuthenticated) { void goto('/auth/login'); return; }
    try {
      blocks = await apiClient.get<PixelBlock[]>('/api/v1/users/me/pixels');
    } catch (e: unknown) {
      error = e instanceof Error ? e.message : 'Failed to load pixels';
    } finally {
      loading = false;
    }
  });
</script>

<svelte:head><title>Profile — Pixelistan</title></svelte:head>

<div class="max-w-4xl mx-auto px-4 py-8">
  <div class="glass rounded-2xl p-6 mb-8 border border-accent-indigo/20">
    <h1 class="text-2xl font-bold text-white">@{$currentUser?.username}</h1>
    <p class="text-slate-400 text-sm">{$currentUser?.email}</p>
    <p class="text-xs text-slate-500 mt-1">Member since {new Date($currentUser?.createdAt ?? '').toLocaleDateString('ru-RU')}</p>
  </div>

  <h2 class="text-lg font-semibold text-white mb-4">My Pixels ({blocks.length})</h2>

  {#if loading}
    <p class="text-slate-400">Loading...</p>
  {:else if error}
    <p role="alert" class="text-red-400">{error}</p>
  {:else if blocks.length === 0}
    <div class="text-center py-12 text-slate-400">
      <p>No pixels yet.</p>
      <a href="/buy" class="mt-2 inline-block text-accent-indigo hover:underline">Buy your first block →</a>
    </div>
  {:else}
    <div class="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 gap-4">
      {#each blocks as block}
        <a href="/block/{block.id}" class="glass rounded-xl overflow-hidden hover:border-accent-indigo/40 border border-border/40 transition-colors">
          {#if block.imageUrl}
            <img src={block.imageUrl} alt={block.title} class="w-full aspect-square object-cover" />
          {:else}
            <div class="w-full aspect-square bg-surface flex items-center justify-center">
              <span class="text-slate-500 text-xs">{block.width}×{block.height}</span>
            </div>
          {/if}
          <div class="p-2">
            <p class="text-xs text-white truncate">{block.title}</p>
            <p class="text-xs text-slate-500">{block.status}</p>
          </div>
        </a>
      {/each}
    </div>
  {/if}
</div>
