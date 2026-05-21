import { writable } from 'svelte/store';
import type { CanvasBlock, ViewportBounds } from '$lib/types/canvas.types';
import type { PixelBlock } from '$lib/types/api.types';

interface CanvasState {
  blocks: Map<string, CanvasBlock>;
  viewport: ViewportBounds;
  hoveredBlockId: string | null;
  selectedBlockId: string | null;
  isLoading: boolean;
}

function createCanvasStore() {
  const { subscribe, update } = writable<CanvasState>({
    blocks: new Map(),
    viewport: { x: 0, y: 0, width: 1000, height: 1000 },
    hoveredBlockId: null,
    selectedBlockId: null,
    isLoading: false,
  });

  return {
    subscribe,
    addBlock(block: PixelBlock) {
      update((state) => {
        state.blocks.set(block.id, {
          id: block.id,
          x: block.x, y: block.y, width: block.width, height: block.height,
          imageUrl: block.imageUrl, title: block.title,
          ownerUsername: block.ownerUsername, url: block.url,
        });
        return { ...state };
      });
    },
    addBlocks(blocks: PixelBlock[]) {
      update((state) => {
        blocks.forEach((b) =>
          state.blocks.set(b.id, {
            id: b.id, x: b.x, y: b.y, width: b.width, height: b.height,
            imageUrl: b.imageUrl, title: b.title, ownerUsername: b.ownerUsername, url: b.url,
          })
        );
        return { ...state };
      });
    },
    setViewport(viewport: ViewportBounds) {
      update((state) => ({ ...state, viewport }));
    },
    setHovered(id: string | null) {
      update((state) => ({ ...state, hoveredBlockId: id }));
    },
    setSelected(id: string | null) {
      update((state) => ({ ...state, selectedBlockId: id }));
    },
    setLoading(isLoading: boolean) {
      update((state) => ({ ...state, isLoading }));
    },
  };
}

export const canvasStore = createCanvasStore();
