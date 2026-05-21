import * as PIXI from 'pixi.js';
import { SpatialIndex } from './SpatialIndex';
import type { CanvasBlock } from '$lib/types/canvas.types';

export class HoverLayer {
  private graphics: PIXI.Graphics;
  private onMove: (e: PIXI.FederatedPointerEvent) => void;
  private onOut: () => void;

  constructor(
    private parent: PIXI.Container,
    private spatialIndex: SpatialIndex,
    private onHover: (block: CanvasBlock | null, screenX: number, screenY: number) => void
  ) {
    this.graphics = new PIXI.Graphics();
    parent.addChild(this.graphics);

    parent.eventMode = 'static';
    parent.hitArea = new PIXI.Rectangle(0, 0, 1000, 1000);

    this.onMove = (e: PIXI.FederatedPointerEvent) => {
      const pos = e.getLocalPosition(parent);
      const block = spatialIndex.getAt(Math.floor(pos.x), Math.floor(pos.y));
      this.drawHighlight(block);
      onHover(block, e.clientX, e.clientY);
    };

    this.onOut = () => {
      this.graphics.clear();
      onHover(null, 0, 0);
    };

    parent.on('pointermove', this.onMove);
    parent.on('pointerout', this.onOut);
  }

  destroy() {
    this.parent.off('pointermove', this.onMove);
    this.parent.off('pointerout', this.onOut);
    this.graphics.destroy();
  }

  private drawHighlight(block: CanvasBlock | null) {
    this.graphics.clear();
    if (!block) return;
    this.graphics.lineStyle(2, 0x6366f1, 0.9);
    this.graphics.drawRect(block.x, block.y, block.width, block.height);
  }
}
