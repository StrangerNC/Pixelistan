import { writable } from 'svelte/store';
import type { PixelBlock, Stats } from '$lib/types/api.types';

interface RealtimeState {
  connected: boolean;
  recentPurchases: PixelBlock[];
  stats: Stats | null;
}

function createRealtimeStore() {
  const { subscribe, update } = writable<RealtimeState>({
    connected: false,
    recentPurchases: [],
    stats: null,
  });

  return {
    subscribe,
    setConnected(connected: boolean) {
      update((s) => ({ ...s, connected }));
    },
    addPurchase(block: PixelBlock) {
      update((s) => ({
        ...s,
        recentPurchases: [block, ...s.recentPurchases.slice(0, 9)],
      }));
    },
    updateStats(stats: Stats) {
      update((s) => ({ ...s, stats }));
    },
  };
}

export const realtimeStore = createRealtimeStore();
