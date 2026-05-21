export interface CanvasBlock {
  id: string;
  x: number;
  y: number;
  width: number;
  height: number;
  imageUrl: string | null;
  title: string;
  ownerUsername: string;
  url: string | null;
}

export interface ViewportBounds {
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface SelectionRect {
  x: number;
  y: number;
  width: number;
  height: number;
}
