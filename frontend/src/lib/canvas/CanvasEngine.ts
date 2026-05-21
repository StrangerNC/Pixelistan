import * as PIXI from 'pixi.js';
import { Viewport } from 'pixi-viewport';
import { SpatialIndex } from './SpatialIndex';
import { ChunkLoader } from './ChunkLoader';
import { BlockRenderer } from './BlockRenderer';
import { SelectionLayer } from './SelectionLayer';
import { HoverLayer } from './HoverLayer';
import type { CanvasBlock, SelectionRect, ViewportBounds } from '$lib/types/canvas.types';

const CANVAS_SIZE = 1000;

export interface CanvasEngineCallbacks {
  onHover: (block: CanvasBlock | null, screenX: number, screenY: number) => void;
  onBlockClick: (block: CanvasBlock) => void;
  onSelect: (rect: SelectionRect) => void;
  onViewportChange: (bounds: ViewportBounds) => void;
}

export class CanvasEngine {
  private app: PIXI.Application;
  private viewport: Viewport;
  private spatialIndex: SpatialIndex;
  private chunkLoader: ChunkLoader;
  private blockRenderer: BlockRenderer;
  private selectionLayer: SelectionLayer;
  private hoverLayer: HoverLayer;
  private loadDebounce: ReturnType<typeof setTimeout> | null = null;
  private destroyed = false;
  private pointerDownPos: { x: number; y: number } | null = null;

  constructor(canvas: HTMLCanvasElement, callbacks: CanvasEngineCallbacks) {
    this.app = new PIXI.Application({
      view: canvas,
      resizeTo: canvas.parentElement!,
      backgroundColor: 0x0a0a0f,
      antialias: true,
    });

    this.viewport = new Viewport({
      screenWidth: canvas.clientWidth,
      screenHeight: canvas.clientHeight,
      worldWidth: CANVAS_SIZE,
      worldHeight: CANVAS_SIZE,
    });

    this.app.stage.addChild(this.viewport);
    this.viewport
      .drag()
      .pinch()
      .wheel()
      .decelerate({ friction: 0.94 })
      .clampZoom({ minScale: 0.1, maxScale: 10 });

    // Draw canvas border
    const border = new PIXI.Graphics();
    border.lineStyle(2, 0x6366f1, 0.4);
    border.drawRect(0, 0, CANVAS_SIZE, CANVAS_SIZE);
    this.viewport.addChild(border);

    // Draw 100px grid
    const grid = this.drawGrid();
    this.viewport.addChild(grid);

    this.spatialIndex = new SpatialIndex();
    this.chunkLoader = new ChunkLoader();
    this.blockRenderer = new BlockRenderer(this.viewport);

    this.hoverLayer = new HoverLayer(this.viewport, this.spatialIndex, callbacks.onHover);
    this.selectionLayer = new SelectionLayer(this.viewport, this.spatialIndex);

    // Click on block (track pointer movement to distinguish click from drag)
    this.viewport.on('pointerdown', (e: PIXI.FederatedPointerEvent) => {
      const pos = e.getLocalPosition(this.viewport);
      this.pointerDownPos = { x: pos.x, y: pos.y };
    });

    this.viewport.on('pointerup', (e: PIXI.FederatedPointerEvent) => {
      if (!this.pointerDownPos) return;
      const pos = e.getLocalPosition(this.viewport);
      const dx = pos.x - this.pointerDownPos.x;
      const dy = pos.y - this.pointerDownPos.y;
      this.pointerDownPos = null;
      if (Math.sqrt(dx * dx + dy * dy) > 5) return; // was a drag
      const block = this.spatialIndex.getAt(Math.floor(pos.x), Math.floor(pos.y));
      if (block) callbacks.onBlockClick(block);
    });

    // Viewport change → load chunks
    this.viewport.on('moved', () => {
      const bounds = this.getViewportBounds();
      callbacks.onViewportChange(bounds);
      this.debouncedLoadChunks();
      this.blockRenderer.updateLOD(this.viewport.scale.x);
    });

    // Initial load
    this.loadChunks();
  }

  addBlock(block: CanvasBlock) {
    this.spatialIndex.insert(block);
    this.blockRenderer.addBlock(block, this.viewport.scale.x);
  }

  addBlocks(blocks: CanvasBlock[]) {
    blocks.forEach((b) => {
      this.spatialIndex.insert(b);
      this.blockRenderer.addBlock(b, this.viewport.scale.x);
    });
  }

  enableSelection(onSelect: (rect: SelectionRect) => void) {
    this.selectionLayer.enable(onSelect);
    this.viewport.plugins.pause('drag');
    this.viewport.plugins.pause('pinch');
    this.viewport.plugins.pause('wheel');
  }

  disableSelection() {
    this.selectionLayer.disable();
    this.viewport.plugins.resume('drag');
    this.viewport.plugins.resume('pinch');
    this.viewport.plugins.resume('wheel');
  }

  centerCanvas() {
    this.viewport.fit();
    this.viewport.moveCenter(CANVAS_SIZE / 2, CANVAS_SIZE / 2);
  }

  destroy() {
    this.destroyed = true;
    if (this.loadDebounce) clearTimeout(this.loadDebounce);
    this.hoverLayer.destroy();
    this.blockRenderer.destroy();
    this.app.destroy(true, { children: true, texture: true, baseTexture: true });
  }

  private getViewportBounds(): ViewportBounds {
    const rect = this.viewport.getVisibleBounds();
    return {
      x: Math.max(0, Math.floor(rect.x)),
      y: Math.max(0, Math.floor(rect.y)),
      width: Math.min(CANVAS_SIZE, Math.ceil(rect.width)),
      height: Math.min(CANVAS_SIZE, Math.ceil(rect.height)),
    };
  }

  private debouncedLoadChunks() {
    if (this.loadDebounce) clearTimeout(this.loadDebounce);
    this.loadDebounce = setTimeout(() => this.loadChunks(), 200);
  }

  private async loadChunks() {
    const bounds = this.getViewportBounds();
    await this.chunkLoader.loadViewport(bounds, (blocks) => {
      if (!this.destroyed) this.addBlocks(blocks);
    });
  }

  private drawGrid(): PIXI.Graphics {
    const g = new PIXI.Graphics();
    g.lineStyle(0.5, 0x1e1e2e, 0.3);
    for (let i = 0; i <= CANVAS_SIZE; i += 100) {
      g.moveTo(i, 0);
      g.lineTo(i, CANVAS_SIZE);
      g.moveTo(0, i);
      g.lineTo(CANVAS_SIZE, i);
    }
    return g;
  }
}
