import type { CanvasBlock } from '$lib/types/canvas.types';

interface Rect { x: number; y: number; width: number; height: number; }

export class SpatialIndex {
  private blocks = new Map<string, CanvasBlock>();

  insert(block: CanvasBlock) {
    this.blocks.set(block.id, block);
  }

  remove(id: string) {
    this.blocks.delete(id);
  }

  clear() {
    this.blocks.clear();
  }

  query(rect: Rect): CanvasBlock[] {
    const results: CanvasBlock[] = [];
    for (const block of this.blocks.values()) {
      if (
        block.x < rect.x + rect.width &&
        block.x + block.width > rect.x &&
        block.y < rect.y + rect.height &&
        block.y + block.height > rect.y
      ) {
        results.push(block);
      }
    }
    return results;
  }

  getAt(px: number, py: number): CanvasBlock | null {
    for (const block of this.blocks.values()) {
      if (px >= block.x && px < block.x + block.width &&
          py >= block.y && py < block.y + block.height) {
        return block;
      }
    }
    return null;
  }

  getAll(): CanvasBlock[] {
    return Array.from(this.blocks.values());
  }
}
