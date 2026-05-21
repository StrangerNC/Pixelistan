import type { CanvasBlock, ViewportBounds } from '$lib/types/canvas.types';
import { pixelService } from '$lib/services/pixel.service';

const CHUNK_SIZE = 100;

export class ChunkLoader {
  private loadedChunks = new Set<string>();
  private loadingChunks = new Set<string>();

  private chunkKey(cx: number, cy: number) {
    return `${cx}:${cy}`;
  }

  async loadViewport(viewport: ViewportBounds, onBlocks: (blocks: CanvasBlock[]) => void) {
    const startCX = Math.floor(viewport.x / CHUNK_SIZE);
    const startCY = Math.floor(viewport.y / CHUNK_SIZE);
    const endCX = Math.floor((viewport.x + viewport.width) / CHUNK_SIZE);
    const endCY = Math.floor((viewport.y + viewport.height) / CHUNK_SIZE);

    const promises: Promise<void>[] = [];

    for (let cx = startCX; cx <= endCX; cx++) {
      for (let cy = startCY; cy <= endCY; cy++) {
        const key = this.chunkKey(cx, cy);
        if (this.loadedChunks.has(key) || this.loadingChunks.has(key)) continue;

        this.loadingChunks.add(key);
        promises.push(
          pixelService
            .getViewport(cx * CHUNK_SIZE, cy * CHUNK_SIZE, CHUNK_SIZE, CHUNK_SIZE)
            .then((blocks) => {
              this.loadedChunks.add(key);
              this.loadingChunks.delete(key);
              if (blocks.length > 0) {
                onBlocks(
                  blocks.map((b) => ({
                    id: b.id, x: b.x, y: b.y, width: b.width, height: b.height,
                    imageUrl: b.imageUrl, title: b.title, ownerUsername: b.ownerUsername, url: b.url,
                  }))
                );
              }
            })
            .catch(() => {
              this.loadingChunks.delete(key);
            })
        );
      }
    }

    await Promise.all(promises);
  }

  invalidateChunksInRegion(x: number, y: number, width: number, height: number) {
    const startCX = Math.floor(x / CHUNK_SIZE);
    const startCY = Math.floor(y / CHUNK_SIZE);
    const endCX = Math.floor((x + width) / CHUNK_SIZE);
    const endCY = Math.floor((y + height) / CHUNK_SIZE);

    for (let cx = startCX; cx <= endCX; cx++) {
      for (let cy = startCY; cy <= endCY; cy++) {
        this.loadedChunks.delete(this.chunkKey(cx, cy));
      }
    }
  }
}
