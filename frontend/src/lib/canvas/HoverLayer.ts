import * as PIXI from 'pixi.js';
import { SpatialIndex } from './SpatialIndex';
import type { CanvasBlock } from '$lib/types/canvas.types';

export class HoverLayer {
  private graphics: PIXI.Graphics;

  constructor(parent: PIXI.Container, private spatialIndex: SpatialIndex,
    private onHover: (block: CanvasBlock | null, screenX: number, screenY: number) => void) {
    this.graphics = new PIXI.Graphics();
    parent.addChild(this.graphics);

    parent.interactive = true;
    parent.on('pointermove', (e: PIXI.FederatedPointerEvent) => {
      const pos = e.getLocalPosition(parent);
      const block = spatialIndex.getAt(Math.floor(pos.x), Math.floor(pos.y));
      this.drawHighlight(block);
      onHover(block, e.clientX, e.clientY);
    });

    parent.on('pointerout', () => {
      this.graphics.clear();
      onHover(null, 0, 0);
    });
  }

  private drawHighlight(block: CanvasBlock | null) {
    this.graphics.clear();
    if (!block) return;
    this.graphics.lineStyle(2, 0x6366f1, 0.9);
    this.graphics.drawRect(block.x, block.y, block.width, block.height);
  }
}
