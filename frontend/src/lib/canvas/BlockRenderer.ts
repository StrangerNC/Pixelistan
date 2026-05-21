import * as PIXI from 'pixi.js';
import type { CanvasBlock } from '$lib/types/canvas.types';

const COLORS = [0x6366f1, 0x8b5cf6, 0x06b6d4, 0x10b981, 0xf59e0b, 0xef4444];

function getColor(id: string): number {
  let hash = 0;
  for (const c of id) hash = (hash * 31 + c.charCodeAt(0)) | 0;
  return COLORS[Math.abs(hash) % COLORS.length];
}

export class BlockRenderer {
  private sprites = new Map<string, PIXI.Sprite | PIXI.Graphics>();
  private textureCache = new Map<string, PIXI.Texture>();
  private container: PIXI.Container;

  constructor(parent: PIXI.Container) {
    this.container = new PIXI.Container();
    parent.addChild(this.container);
  }

  addBlock(block: CanvasBlock, scale: number) {
    if (this.sprites.has(block.id)) return;
    const sprite = this.createSprite(block, scale);
    this.sprites.set(block.id, sprite);
    this.container.addChild(sprite);
  }

  updateBlock(block: CanvasBlock, scale: number) {
    const existing = this.sprites.get(block.id);
    if (existing) {
      this.container.removeChild(existing);
      existing.destroy();
      this.sprites.delete(block.id);
    }
    this.addBlock(block, scale);
  }

  removeBlock(id: string) {
    const sprite = this.sprites.get(id);
    if (sprite) {
      this.container.removeChild(sprite);
      sprite.destroy();
      this.sprites.delete(id);
    }
  }

  updateLOD(scale: number) {
    for (const sprite of this.sprites.values()) {
      if (sprite instanceof PIXI.Sprite) {
        sprite.visible = scale >= 0.2;
      }
    }
  }

  private createSprite(block: CanvasBlock, scale: number): PIXI.Sprite | PIXI.Graphics {
    if (block.imageUrl && scale >= 0.2) {
      let texture = this.textureCache.get(block.imageUrl);
      if (!texture) {
        texture = PIXI.Texture.from(block.imageUrl);
        this.textureCache.set(block.imageUrl, texture);
      }
      const sprite = new PIXI.Sprite(texture);
      sprite.x = block.x;
      sprite.y = block.y;
      sprite.width = block.width;
      sprite.height = block.height;
      sprite.interactive = true;
      return sprite;
    }

    const g = new PIXI.Graphics();
    g.beginFill(getColor(block.id), 0.8);
    g.drawRect(block.x, block.y, block.width, block.height);
    g.endFill();
    g.interactive = true;
    return g;
  }

  clear() {
    for (const sprite of this.sprites.values()) {
      sprite.destroy();
    }
    this.sprites.clear();
    for (const texture of this.textureCache.values()) {
      texture.destroy(true);
    }
    this.textureCache.clear();
    this.container.removeChildren();
  }

  destroy() {
    this.clear();
    this.container.destroy();
  }
}
