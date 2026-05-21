import { writable, derived } from 'svelte/store';
import type { User } from '$lib/types/api.types';
import { setAccessToken } from '$lib/services/api.client';
import { browser } from '$app/environment';

interface AuthState {
  user: User | null;
  accessToken: string | null;
  refreshToken: string | null;
}

function safeParse<T>(raw: string | null): T | null {
  if (!raw) return null;
  try { return JSON.parse(raw) as T; } catch { return null; }
}

function createAuthStore() {
  const stored: AuthState = browser
    ? {
        user: safeParse<User>(localStorage.getItem('auth_user')),
        accessToken: localStorage.getItem('auth_token'),
        refreshToken: localStorage.getItem('auth_refresh'),
      }
    : { user: null, accessToken: null, refreshToken: null };

  if (stored.accessToken) setAccessToken(stored.accessToken);

  const { subscribe, set } = writable<AuthState>(stored);

  return {
    subscribe,
    login(user: User, accessToken: string, refreshToken: string) {
      setAccessToken(accessToken);
      if (browser) {
        localStorage.setItem('auth_user', JSON.stringify(user));
        localStorage.setItem('auth_token', accessToken);
        localStorage.setItem('auth_refresh', refreshToken);
      }
      set({ user, accessToken, refreshToken });
    },
    logout() {
      setAccessToken(null);
      if (browser) {
        localStorage.removeItem('auth_user');
        localStorage.removeItem('auth_token');
        localStorage.removeItem('auth_refresh');
      }
      set({ user: null, accessToken: null, refreshToken: null });
    },
  };
}

export const authStore = createAuthStore();
export const isAuthenticated = derived(authStore, ($auth) => $auth.user !== null);
export const currentUser = derived(authStore, ($auth) => $auth.user);
