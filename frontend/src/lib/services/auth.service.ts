import { get } from 'svelte/store';
import { apiClient } from './api.client';
import { authStore } from '$lib/stores/auth.store';
import type { AuthResult } from '$lib/types/api.types';

export const authService = {
  async register(email: string, username: string, password: string) {
    const result = await apiClient.post<AuthResult>('/api/v1/auth/register', {
      email, username, password,
    });
    authStore.login(result.user, result.accessToken, result.refreshToken);
    return result;
  },

  async login(email: string, password: string) {
    const result = await apiClient.post<AuthResult>('/api/v1/auth/login', {
      email, password,
    });
    authStore.login(result.user, result.accessToken, result.refreshToken);
    return result;
  },

  async logout() {
    const refreshToken = get(authStore).refreshToken;
    await apiClient.post('/api/v1/auth/logout', { refreshToken }).catch(() => {});
    authStore.logout();
  },
};
