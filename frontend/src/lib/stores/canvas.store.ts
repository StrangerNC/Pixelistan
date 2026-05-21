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

function toCanvasBlock(b: PixelBlock): CanvasBlock {
  return {
    id: b.id, x: b.x, y: b.y, width: b.width, height: b.height,
    imageUrl: b.imageUrl, title: b.title, ownerUsername: b.ownerUsername, url: b.url,
  };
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
        const blocks = new Map(state.blocks);
        blocks.set(block.id, toCanvasBlock(block));
        return { ...state, blocks };
      });
    },
    addBlocks(blocks: PixelBlock[]) {
      update((state) => {
        const newBlocks = new Map(state.blocks);
        blocks.forEach((b) => newBlocks.set(b.id, toCanvasBlock(b)));
        return { ...state, blocks: newBlocks };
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
