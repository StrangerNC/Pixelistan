import { apiClient } from './api.client';
import type { UploadResult } from '$lib/types/api.types';

export const uploadService = {
  upload: (file: File) => apiClient.upload<UploadResult>('/api/v1/uploads', file),
};
