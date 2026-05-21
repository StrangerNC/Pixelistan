import * as PIXI from 'pixi.js';
import type { SelectionRect } from '$lib/types/canvas.types';
import { SpatialIndex } from './SpatialIndex';

const SNAP = 10;

export class SelectionLayer {
  private container: PIXI.Container;
  private graphics: PIXI.Graphics;
  private startX = 0;
  private startY = 0;
  public currentRect: SelectionRect | null = null;

  constructor(parent: PIXI.Container, private spatialIndex: SpatialIndex) {
    this.container = new PIXI.Container();
    this.container.eventMode = 'static';
    this.container.hitArea = new PIXI.Rectangle(0, 0, 1000, 1000);
    this.graphics = new PIXI.Graphics();
    this.container.addChild(this.graphics);
    parent.addChild(this.container);
  }

  enable(onSelect: (rect: SelectionRect) => void) {
    this.container.eventMode = 'static';

    this.container.on('pointerdown', (e: PIXI.FederatedPointerEvent) => {
      const pos = e.getLocalPosition(this.container);
      this.startX = Math.round(pos.x / SNAP) * SNAP;
      this.startY = Math.round(pos.y / SNAP) * SNAP;
    });

    this.container.on('pointermove', (e: PIXI.FederatedPointerEvent) => {
      if (!e.buttons) return;
      const pos = e.getLocalPosition(this.container);
      const endX = Math.round(pos.x / SNAP) * SNAP;
      const endY = Math.round(pos.y / SNAP) * SNAP;

      const x = Math.min(this.startX, endX);
      const y = Math.min(this.startY, endY);
      const w = Math.max(SNAP, Math.abs(endX - this.startX));
      const h = Math.max(SNAP, Math.abs(endY - this.startY));
      this.currentRect = { x, y, width: w, height: h };
      this.drawSelection(this.currentRect);
    });

    this.container.on('pointerup', () => {
      if (this.currentRect) onSelect(this.currentRect);
    });
  }

  disable() {
    this.container.eventMode = 'none';
    this.container.removeAllListeners();
    this.graphics.clear();
    this.currentRect = null;
  }

  private drawSelection(rect: SelectionRect) {
    const hasOverlap = this.spatialIndex.query(rect).length > 0;
    this.graphics.clear();
    this.graphics.lineStyle(2, hasOverlap ? 0xef4444 : 0x22c55e, 1);
    this.graphics.beginFill(hasOverlap ? 0xef4444 : 0x22c55e, 0.15);
    this.graphics.drawRect(rect.x, rect.y, rect.width, rect.height);
    this.graphics.endFill();
  }
}
