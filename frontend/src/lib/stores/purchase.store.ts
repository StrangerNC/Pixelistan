import { writable } from 'svelte/store';
import type { SelectionRect } from '$lib/types/canvas.types';

export type PurchaseStep = 'idle' | 'selecting' | 'details' | 'confirming' | 'success';

interface PurchaseState {
  step: PurchaseStep;
  selection: SelectionRect | null;
  price: number | null;
  uploadId: string | null;
  uploadUrl: string | null;
  title: string;
  url: string;
  error: string | null;
}

function createPurchaseStore() {
  const { subscribe, set, update } = writable<PurchaseState>({
    step: 'idle',
    selection: null,
    price: null,
    uploadId: null,
    uploadUrl: null,
    title: '',
    url: '',
    error: null,
  });

  return {
    subscribe,
    startSelection() {
      update((s) => ({ ...s, step: 'selecting' as PurchaseStep, selection: null, error: null }));
    },
    setSelection(rect: SelectionRect, price: number) {
      update((s) => ({ ...s, selection: rect, price, step: 'details' as PurchaseStep }));
    },
    setUpload(uploadId: string, uploadUrl: string) {
      update((s) => ({ ...s, uploadId, uploadUrl }));
    },
    setDetails(title: string, url: string) {
      update((s) => ({ ...s, title, url, step: 'confirming' as PurchaseStep }));
    },
    setSuccess() {
      update((s) => ({ ...s, step: 'success' as PurchaseStep }));
    },
    setError(error: string) {
      update((s) => ({ ...s, error }));
    },
    reset() {
      set({ step: 'idle', selection: null, price: null, uploadId: null, uploadUrl: null, title: '', url: '', error: null });
    },
  };
}

export const purchaseStore = createPurchaseStore();
