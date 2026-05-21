import { apiClient } from './api.client';
import type { PixelBlock, ValidationResult } from '$lib/types/api.types';

export const pixelService = {
  getViewport: (x: number, y: number, w: number, h: number) =>
    apiClient.get<PixelBlock[]>(`/api/v1/pixels?x=${x}&y=${y}&w=${w}&h=${h}`),

  getBlock: (id: string) =>
    apiClient.get<PixelBlock>(`/api/v1/pixels/${id}`),

  validate: (x: number, y: number, width: number, height: number) =>
    apiClient.post<ValidationResult>('/api/v1/pixels/validate', { x, y, width, height }),

  purchase: (x: number, y: number, width: number, height: number, title: string, url: string | null, uploadId: string) =>
    apiClient.post<PixelBlock>('/api/v1/pixels/purchase', { x, y, width, height, title, url, uploadId }),

  search: (q: string) =>
    apiClient.get<PixelBlock[]>(`/api/v1/pixels/search?q=${encodeURIComponent(q)}`),
};
