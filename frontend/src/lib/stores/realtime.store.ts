import { writable } from 'svelte/store';
import type { PixelBlock, Stats } from '$lib/types/api.types';

interface RealtimeState {
  connected: boolean;
  recentPurchases: PixelBlock[];
  stats: Stats | null;
}

export const realtimeStore = writable<RealtimeState>({
  connected: false,
  recentPurchases: [],
  stats: null,
});

export function addRecentPurchase(block: PixelBlock) {
  realtimeStore.update((s) => ({
    ...s,
    recentPurchases: [block, ...s.recentPurchases.slice(0, 9)],
  }));
}

export function updateStats(stats: Stats) {
  realtimeStore.update((s) => ({ ...s, stats }));
}
