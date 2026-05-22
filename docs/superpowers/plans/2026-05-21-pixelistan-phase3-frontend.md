# Pixelistan Phase 3: Frontend Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the full SvelteKit frontend — API client, Svelte stores, PixiJS canvas engine with ChunkLoader/QuadTree/LOD, purchase wizard, auth pages, profile page, admin panel, and SignalR realtime integration.

**Architecture:** SvelteKit with SSR for `/block/[id]` (SEO), CSR for canvas. PixiJS canvas engine is a pure TypeScript class instantiated in a Svelte component. Stores are writable Svelte stores. API client is a singleton with JWT token injection. Phase 1 and Phase 2 must be complete.

**Tech Stack:** SvelteKit, TypeScript, TailwindCSS, PixiJS 8, @pixi/unsafe-eval, @microsoft/signalr, pixi-viewport

---

## File Map

```
frontend/src/
├── routes/
│   ├── +layout.svelte
│   ├── +layout.ts
│   ├── +page.svelte              # Main canvas page
│   ├── buy/+page.svelte          # Purchase wizard
│   ├── block/[id]/
│   │   ├── +page.svelte
│   │   └── +page.server.ts       # SSR
│   ├── profile/+page.svelte
│   ├── admin/+page.svelte
│   └── auth/
│       ├── login/+page.svelte
│       └── register/+page.svelte
└── lib/
    ├── types/
    │   ├── api.types.ts
    │   └── canvas.types.ts
    ├── services/
    │   ├── api.client.ts
    │   ├── auth.service.ts
    │   ├── pixel.service.ts
    │   └── upload.service.ts
    ├── stores/
    │   ├── auth.store.ts
    │   ├── canvas.store.ts
    │   ├── purchase.store.ts
    │   └── realtime.store.ts
    ├── canvas/
    │   ├── CanvasEngine.ts
    │   ├── SpatialIndex.ts
    │   ├── ChunkLoader.ts
    │   ├── BlockRenderer.ts
    │   ├── SelectionLayer.ts
    │   └── HoverLayer.ts
    ├── realtime/
    │   └── signalr.client.ts
    └── components/
        ├── Canvas.svelte
        ├── BlockTooltip.svelte
        ├── BlockModal.svelte
        ├── PurchaseWizard.svelte
        ├── StatsPanel.svelte
        ├── ActivityFeed.svelte
        ├── Navbar.svelte
        └── admin/
            ├── BlockCard.svelte
            └── StatsCard.svelte
```

---

### Task 1: Types, API client, stores

**Files:**
- Create: `frontend/src/lib/types/api.types.ts`
- Create: `frontend/src/lib/types/canvas.types.ts`
- Create: `frontend/src/lib/services/api.client.ts`
- Create: `frontend/src/lib/stores/auth.store.ts`
- Create: `frontend/src/lib/stores/canvas.store.ts`
- Create: `frontend/src/lib/stores/purchase.store.ts`
- Create: `frontend/src/lib/stores/realtime.store.ts`

- [ ] **Step 1: Create API types**

```typescript
// frontend/src/lib/types/api.types.ts
export interface PixelBlock {
  id: string;
  x: number;
  y: number;
  width: number;
  height: number;
  title: string;
  url: string | null;
  imageUrl: string | null;
  status: 'PendingModeration' | 'Active' | 'Rejected' | 'Removed';
  ownerUsername: string;
  purchasePrice: number;
  views: number;
  clicks: number;
  createdAt: string;
}

export interface User {
  id: string;
  email: string;
  username: string;
  role: 'User' | 'Admin';
  createdAt: string;
}

export interface AuthResult {
  accessToken: string;
  refreshToken: string;
  user: User;
}

export interface ValidationResult {
  isAvailable: boolean;
  price: number;
  conflictReason: string | null;
}

export interface UploadResult {
  uploadId: string;
  url: string;
  width: number;
  height: number;
}

export interface Stats {
  totalBlocksSold: number;
  totalPixelsSold: number;
  onlineUsers: number;
  totalRevenue: number;
}
```

```typescript
// frontend/src/lib/types/canvas.types.ts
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
```

- [ ] **Step 2: Create API client**

```typescript
// frontend/src/lib/services/api.client.ts
import { browser } from '$app/environment';

const BASE_URL = browser
  ? (import.meta.env.PUBLIC_API_URL ?? 'http://localhost:8080')
  : 'http://backend:8080';

let accessToken: string | null = null;

export function setAccessToken(token: string | null) {
  accessToken = token;
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(options.headers as Record<string, string> ?? {}),
  };

  if (accessToken) {
    headers['Authorization'] = `Bearer ${accessToken}`;
  }

  const res = await fetch(`${BASE_URL}${path}`, { ...options, headers });

  if (!res.ok) {
    const error = await res.json().catch(() => ({ error: res.statusText }));
    throw new Error(error.error ?? `HTTP ${res.status}`);
  }

  if (res.status === 204) return undefined as T;
  return res.json();
}

export const apiClient = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body?: unknown) =>
    request<T>(path, { method: 'POST', body: body ? JSON.stringify(body) : undefined }),
  patch: <T>(path: string, body?: unknown) =>
    request<T>(path, { method: 'PATCH', body: body ? JSON.stringify(body) : undefined }),
  upload: async <T>(path: string, file: File): Promise<T> => {
    const form = new FormData();
    form.append('file', file);
    const res = await fetch(`${BASE_URL}${path}`, {
      method: 'POST',
      headers: accessToken ? { Authorization: `Bearer ${accessToken}` } : {},
      body: form,
    });
    if (!res.ok) throw new Error(`Upload failed: ${res.statusText}`);
    return res.json();
  },
};
```

- [ ] **Step 3: Create auth store**

```typescript
// frontend/src/lib/stores/auth.store.ts
import { writable, derived } from 'svelte/store';
import type { User } from '$lib/types/api.types';
import { setAccessToken } from '$lib/services/api.client';
import { browser } from '$app/environment';

interface AuthState {
  user: User | null;
  accessToken: string | null;
  refreshToken: string | null;
}

function createAuthStore() {
  const stored: AuthState = browser
    ? {
        user: JSON.parse(localStorage.getItem('auth_user') ?? 'null'),
        accessToken: localStorage.getItem('auth_token'),
        refreshToken: localStorage.getItem('auth_refresh'),
      }
    : { user: null, accessToken: null, refreshToken: null };

  if (stored.accessToken) setAccessToken(stored.accessToken);

  const { subscribe, set, update } = writable<AuthState>(stored);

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
```

- [ ] **Step 4: Create canvas store**

```typescript
// frontend/src/lib/stores/canvas.store.ts
import { writable } from 'svelte/store';
import type { CanvasBlock, ViewportBounds } from '$lib/types/canvas.types';
import type { PixelBlock } from '$lib/types/api.types';

interface CanvasState {
  blocks: Map<string, CanvasBlock>;
  viewport: ViewportBounds;
  hoveredBlockId: string | null;
  selectedBlockId: string | null;
  isLoading: boolean;
}

function createCanvasStore() {
  const { subscribe, set, update } = writable<CanvasState>({
    blocks: new Map(),
    viewport: { x: 0, y: 0, width: 1000, height: 1000 },
    hoveredBlockId: null,
    selectedBlockId: null,
    isLoading: false,
  });

  return {
    subscribe,
    addBlock(block: PixelBlock) {
      update((state) => {
        state.blocks.set(block.id, {
          id: block.id,
          x: block.x,
          y: block.y,
          width: block.width,
          height: block.height,
          imageUrl: block.imageUrl,
          title: block.title,
          ownerUsername: block.ownerUsername,
          url: block.url,
        });
        return { ...state };
      });
    },
    addBlocks(blocks: PixelBlock[]) {
      update((state) => {
        blocks.forEach((b) =>
          state.blocks.set(b.id, {
            id: b.id,
            x: b.x, y: b.y, width: b.width, height: b.height,
            imageUrl: b.imageUrl, title: b.title, ownerUsername: b.ownerUsername, url: b.url,
          })
        );
        return { ...state };
      });
    },
    setViewport(viewport: ViewportBounds) {
      update((state) => ({ ...state, viewport }));
    },
    setHovered(id: string | null) {
      update((state) => ({ ...state, hoveredBlockId: id }));
    },
    setSelected(id: string | null) {
      update((state) => ({ ...state, selectedBlockId: id }));
    },
    setLoading(isLoading: boolean) {
      update((state) => ({ ...state, isLoading }));
    },
  };
}

export const canvasStore = createCanvasStore();
```

- [ ] **Step 5: Create purchase store**

```typescript
// frontend/src/lib/stores/purchase.store.ts
import { writable } from 'svelte/store';
import type { SelectionRect } from '$lib/types/canvas.types';

export type PurchaseStep = 'idle' | 'selecting' | 'details' | 'confirming' | 'success';

interface PurchaseState {
  step: PurchaseStep;
  selection: SelectionRect | null;
  price: number | null;
  uploadId: string | null;
  uploadUrl: string | null;
  title: string;
  url: string;
  error: string | null;
}

function createPurchaseStore() {
  const { subscribe, set, update } = writable<PurchaseState>({
    step: 'idle',
    selection: null,
    price: null,
    uploadId: null,
    uploadUrl: null,
    title: '',
    url: '',
    error: null,
  });

  return {
    subscribe,
    startSelection() {
      update((s) => ({ ...s, step: 'selecting', selection: null, error: null }));
    },
    setSelection(rect: SelectionRect, price: number) {
      update((s) => ({ ...s, selection: rect, price, step: 'details' }));
    },
    setUpload(uploadId: string, uploadUrl: string) {
      update((s) => ({ ...s, uploadId, uploadUrl }));
    },
    setDetails(title: string, url: string) {
      update((s) => ({ ...s, title, url, step: 'confirming' }));
    },
    setSuccess() {
      update((s) => ({ ...s, step: 'success' }));
    },
    setError(error: string) {
      update((s) => ({ ...s, error }));
    },
    reset() {
      set({ step: 'idle', selection: null, price: null, uploadId: null, uploadUrl: null, title: '', url: '', error: null });
    },
  };
}

export const purchaseStore = createPurchaseStore();
```

- [ ] **Step 6: Create realtime store**

```typescript
// frontend/src/lib/stores/realtime.store.ts
import { writable } from 'svelte/store';
import type { PixelBlock, Stats } from '$lib/types/api.types';

interface RealtimeState {
  connected: boolean;
  recentPurchases: PixelBlock[];
  stats: Stats | null;
}

export const realtimeStore = writable<RealtimeState>({
  connected: false,
  recentPurchases: [],
  stats: null,
});

export function addRecentPurchase(block: PixelBlock) {
  realtimeStore.update((s) => ({
    ...s,
    recentPurchases: [block, ...s.recentPurchases.slice(0, 9)],
  }));
}

export function updateStats(stats: Stats) {
  realtimeStore.update((s) => ({ ...s, stats }));
}
```

- [ ] **Step 7: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/lib/types/ frontend/src/lib/services/ frontend/src/lib/stores/
git commit -m "feat: add TypeScript types, API client, and Svelte stores"
```

---

### Task 2: Auth services and SignalR client

**Files:**
- Create: `frontend/src/lib/services/auth.service.ts`
- Create: `frontend/src/lib/services/pixel.service.ts`
- Create: `frontend/src/lib/services/upload.service.ts`
- Create: `frontend/src/lib/realtime/signalr.client.ts`

- [ ] **Step 1: Auth service**

```typescript
// frontend/src/lib/services/auth.service.ts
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

  async logout(refreshToken: string) {
    await apiClient.post('/api/v1/auth/logout', { refreshToken }).catch(() => {});
    authStore.logout();
  },
};
```

- [ ] **Step 2: Pixel service**

```typescript
// frontend/src/lib/services/pixel.service.ts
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
```

- [ ] **Step 3: Upload service**

```typescript
// frontend/src/lib/services/upload.service.ts
import { apiClient } from './api.client';
import type { UploadResult } from '$lib/types/api.types';

export const uploadService = {
  upload: (file: File) => apiClient.upload<UploadResult>('/api/v1/uploads', file),
};
```

- [ ] **Step 4: SignalR client**

```typescript
// frontend/src/lib/realtime/signalr.client.ts
import * as signalR from '@microsoft/signalr';
import { browser } from '$app/environment';
import { canvasStore } from '$lib/stores/canvas.store';
import { realtimeStore, addRecentPurchase, updateStats } from '$lib/stores/realtime.store';
import type { PixelBlock, Stats } from '$lib/types/api.types';

const SIGNALR_URL = browser
  ? (import.meta.env.PUBLIC_SIGNALR_URL ?? 'http://localhost:8080/hubs/canvas')
  : '';

let connection: signalR.HubConnection | null = null;

export function getSignalRConnection() {
  if (!browser || connection) return connection;

  connection = new signalR.HubConnectionBuilder()
    .withUrl(SIGNALR_URL)
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .build();

  connection.on('BlockPurchased', (block: PixelBlock) => {
    canvasStore.addBlock(block);
    addRecentPurchase(block);
  });

  connection.on('StatsUpdated', (stats: Stats) => {
    updateStats(stats);
  });

  connection.onreconnecting(() => {
    realtimeStore.update((s) => ({ ...s, connected: false }));
  });

  connection.onreconnected(() => {
    realtimeStore.update((s) => ({ ...s, connected: true }));
  });

  connection.onclose(() => {
    realtimeStore.update((s) => ({ ...s, connected: false }));
  });

  return connection;
}

export async function startSignalR() {
  const conn = getSignalRConnection();
  if (!conn || conn.state !== signalR.HubConnectionState.Disconnected) return;

  try {
    await conn.start();
    realtimeStore.update((s) => ({ ...s, connected: true }));
    await conn.invoke('JoinViewport', 0, 0, 1000, 1000);
  } catch (err) {
    console.error('SignalR connection failed:', err);
  }
}

export async function stopSignalR() {
  if (connection?.state === signalR.HubConnectionState.Connected) {
    await connection.stop();
  }
}
```

- [ ] **Step 5: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/lib/services/ frontend/src/lib/realtime/
git commit -m "feat: add auth/pixel/upload services and SignalR client"
```

---

### Task 3: PixiJS Canvas Engine

**Files:**
- Create: `frontend/src/lib/canvas/SpatialIndex.ts`
- Create: `frontend/src/lib/canvas/ChunkLoader.ts`
- Create: `frontend/src/lib/canvas/BlockRenderer.ts`
- Create: `frontend/src/lib/canvas/SelectionLayer.ts`
- Create: `frontend/src/lib/canvas/HoverLayer.ts`
- Create: `frontend/src/lib/canvas/CanvasEngine.ts`

- [ ] **Step 1: Install pixi.js v7 and pixi-viewport (v5 is compatible with PixiJS 7)**

PixiJS 8 has breaking API changes incompatible with pixi-viewport v5. Use PixiJS 7:

```bash
cd /Users/cursed/Projects/Pixelistan/frontend
npm remove pixi.js
npm install pixi.js@7 pixi-viewport@5
```

Update `frontend/package.json` imports: PixiJS 7 uses the same `pixi.js` import. No code changes needed.

- [ ] **Step 2: SpatialIndex (QuadTree)**

```typescript
// frontend/src/lib/canvas/SpatialIndex.ts
import type { CanvasBlock } from '$lib/types/canvas.types';

interface Rect { x: number; y: number; width: number; height: number; }

export class SpatialIndex {
  private blocks = new Map<string, CanvasBlock>();

  insert(block: CanvasBlock) {
    this.blocks.set(block.id, block);
  }

  remove(id: string) {
    this.blocks.delete(id);
  }

  clear() {
    this.blocks.clear();
  }

  query(rect: Rect): CanvasBlock[] {
    const results: CanvasBlock[] = [];
    for (const block of this.blocks.values()) {
      if (
        block.x < rect.x + rect.width &&
        block.x + block.width > rect.x &&
        block.y < rect.y + rect.height &&
        block.y + block.height > rect.y
      ) {
        results.push(block);
      }
    }
    return results;
  }

  getAt(px: number, py: number): CanvasBlock | null {
    for (const block of this.blocks.values()) {
      if (px >= block.x && px < block.x + block.width &&
          py >= block.y && py < block.y + block.height) {
        return block;
      }
    }
    return null;
  }

  getAll(): CanvasBlock[] {
    return Array.from(this.blocks.values());
  }
}
```

- [ ] **Step 3: ChunkLoader**

```typescript
// frontend/src/lib/canvas/ChunkLoader.ts
import type { CanvasBlock, ViewportBounds } from '$lib/types/canvas.types';
import { pixelService } from '$lib/services/pixel.service';

const CHUNK_SIZE = 100;

export class ChunkLoader {
  private loadedChunks = new Set<string>();
  private loadingChunks = new Set<string>();

  private chunkKey(cx: number, cy: number) {
    return `${cx}:${cy}`;
  }

  async loadViewport(viewport: ViewportBounds, onBlocks: (blocks: CanvasBlock[]) => void) {
    const startCX = Math.floor(viewport.x / CHUNK_SIZE);
    const startCY = Math.floor(viewport.y / CHUNK_SIZE);
    const endCX = Math.floor((viewport.x + viewport.width) / CHUNK_SIZE);
    const endCY = Math.floor((viewport.y + viewport.height) / CHUNK_SIZE);

    const promises: Promise<void>[] = [];

    for (let cx = startCX; cx <= endCX; cx++) {
      for (let cy = startCY; cy <= endCY; cy++) {
        const key = this.chunkKey(cx, cy);
        if (this.loadedChunks.has(key) || this.loadingChunks.has(key)) continue;

        this.loadingChunks.add(key);
        promises.push(
          pixelService
            .getViewport(cx * CHUNK_SIZE, cy * CHUNK_SIZE, CHUNK_SIZE, CHUNK_SIZE)
            .then((blocks) => {
              this.loadedChunks.add(key);
              this.loadingChunks.delete(key);
              if (blocks.length > 0) {
                onBlocks(
                  blocks.map((b) => ({
                    id: b.id, x: b.x, y: b.y, width: b.width, height: b.height,
                    imageUrl: b.imageUrl, title: b.title, ownerUsername: b.ownerUsername, url: b.url,
                  }))
                );
              }
            })
            .catch(() => {
              this.loadingChunks.delete(key);
            })
        );
      }
    }

    await Promise.all(promises);
  }

  invalidateChunksInRegion(x: number, y: number, width: number, height: number) {
    const startCX = Math.floor(x / CHUNK_SIZE);
    const startCY = Math.floor(y / CHUNK_SIZE);
    const endCX = Math.floor((x + width) / CHUNK_SIZE);
    const endCY = Math.floor((y + height) / CHUNK_SIZE);

    for (let cx = startCX; cx <= endCX; cx++) {
      for (let cy = startCY; cy <= endCY; cy++) {
        this.loadedChunks.delete(this.chunkKey(cx, cy));
      }
    }
  }
}
```

- [ ] **Step 4: BlockRenderer with LOD**

```typescript
// frontend/src/lib/canvas/BlockRenderer.ts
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
      this.sprites.delete(block.id);
    }
    this.addBlock(block, scale);
  }

  removeBlock(id: string) {
    const sprite = this.sprites.get(id);
    if (sprite) {
      this.container.removeChild(sprite);
      this.sprites.delete(id);
    }
  }

  updateLOD(scale: number) {
    // At very low zoom, replace sprites with colored rects
    for (const [id, sprite] of this.sprites) {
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
    this.container.removeChildren();
    this.sprites.clear();
  }
}
```

- [ ] **Step 5: SelectionLayer**

```typescript
// frontend/src/lib/canvas/SelectionLayer.ts
import * as PIXI from 'pixi.js';
import type { SelectionRect } from '$lib/types/canvas.types';
import { SpatialIndex } from './SpatialIndex';

const SNAP = 10;

export class SelectionLayer {
  private container: PIXI.Container;
  private graphics: PIXI.Graphics;
  private active = false;
  private startX = 0;
  private startY = 0;
  public currentRect: SelectionRect | null = null;

  constructor(parent: PIXI.Container, private spatialIndex: SpatialIndex) {
    this.container = new PIXI.Container();
    this.graphics = new PIXI.Graphics();
    this.container.addChild(this.graphics);
    parent.addChild(this.container);
  }

  enable(onSelect: (rect: SelectionRect) => void) {
    this.active = true;
    this.container.interactive = true;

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
    this.active = false;
    this.container.interactive = false;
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
```

- [ ] **Step 6: HoverLayer**

```typescript
// frontend/src/lib/canvas/HoverLayer.ts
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
```

- [ ] **Step 7: CanvasEngine**

```typescript
// frontend/src/lib/canvas/CanvasEngine.ts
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
      events: this.app.renderer.events,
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

    // Draw grid at low zoom
    const grid = this.drawGrid();
    this.viewport.addChild(grid);

    this.spatialIndex = new SpatialIndex();
    this.chunkLoader = new ChunkLoader();
    this.blockRenderer = new BlockRenderer(this.viewport);

    this.hoverLayer = new HoverLayer(this.viewport, this.spatialIndex, callbacks.onHover);
    this.selectionLayer = new SelectionLayer(this.viewport, this.spatialIndex);

    // Click on block
    this.viewport.on('pointerup', (e: PIXI.FederatedPointerEvent) => {
      const pos = e.getLocalPosition(this.viewport);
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
    this.viewport.pause = true;
  }

  disableSelection() {
    this.selectionLayer.disable();
    this.viewport.pause = false;
  }

  centerCanvas() {
    this.viewport.fit();
    this.viewport.moveCenter(CANVAS_SIZE / 2, CANVAS_SIZE / 2);
  }

  destroy() {
    this.app.destroy(false);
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
    await this.chunkLoader.loadViewport(bounds, (blocks) => this.addBlocks(blocks));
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
```

- [ ] **Step 8: Verify TypeScript compiles**

```bash
cd /Users/cursed/Projects/Pixelistan/frontend && npm run check
```

Expected: No TypeScript errors (warnings about PIXI types are acceptable)

- [ ] **Step 9: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/lib/canvas/
git commit -m "feat: implement PixiJS canvas engine with SpatialIndex, ChunkLoader, LOD, SelectionLayer"
```

---

### Task 4: Layout and Navbar component

**Files:**
- Create: `frontend/src/lib/components/Navbar.svelte`
- Create: `frontend/src/routes/+layout.svelte`
- Create: `frontend/src/routes/+layout.ts`

- [ ] **Step 1: Create Navbar**

```svelte
<!-- frontend/src/lib/components/Navbar.svelte -->
<script lang="ts">
  import { currentUser, isAuthenticated } from '$lib/stores/auth.store';
  import { authService } from '$lib/services/auth.service';
  import { goto } from '$app/navigation';
  import { get } from 'svelte/store';

  async function handleLogout() {
    const auth = get({ subscribe: (fn: any) => { fn({ refreshToken: localStorage.getItem('auth_refresh') }); return () => {}; } } as any);
    await authService.logout(localStorage.getItem('auth_refresh') ?? '');
    goto('/');
  }
</script>

<nav class="fixed top-0 left-0 right-0 z-50 flex items-center justify-between px-6 py-3 glass border-b border-accent-indigo/20">
  <a href="/" class="text-xl font-bold tracking-tight neon-text text-accent-indigo">
    PIXELISTAN
  </a>

  <div class="flex items-center gap-4">
    {#if $isAuthenticated}
      <span class="text-sm text-slate-400">@{$currentUser?.username}</span>
      <a href="/profile" class="text-sm text-slate-300 hover:text-white transition-colors">Profile</a>
      {#if $currentUser?.role === 'Admin'}
        <a href="/admin" class="text-sm text-red-400 hover:text-red-300 transition-colors">Admin</a>
      {/if}
      <button
        on:click={handleLogout}
        class="text-sm text-slate-400 hover:text-white transition-colors"
      >Logout</button>
    {:else}
      <a href="/auth/login" class="text-sm text-slate-300 hover:text-white transition-colors">Login</a>
      <a
        href="/auth/register"
        class="px-4 py-1.5 text-sm bg-accent-indigo hover:bg-accent-indigo/80 text-white rounded-lg transition-colors"
      >Get Started</a>
    {/if}
  </div>
</nav>
```

- [ ] **Step 2: Create layout**

```typescript
// frontend/src/routes/+layout.ts
export const ssr = false;
```

```svelte
<!-- frontend/src/routes/+layout.svelte -->
<script lang="ts">
  import '../app.css';
  import Navbar from '$lib/components/Navbar.svelte';
  import { onMount } from 'svelte';
  import { startSignalR, stopSignalR } from '$lib/realtime/signalr.client';

  onMount(() => {
    startSignalR();
    return () => stopSignalR();
  });
</script>

<Navbar />
<main class="min-h-screen bg-bg text-slate-200 pt-14">
  <slot />
</main>
```

- [ ] **Step 3: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/lib/components/Navbar.svelte frontend/src/routes/+layout*
git commit -m "feat: add layout, Navbar, and SignalR initialization"
```

---

### Task 5: Canvas page (main page)

**Files:**
- Create: `frontend/src/lib/components/Canvas.svelte`
- Create: `frontend/src/lib/components/BlockTooltip.svelte`
- Create: `frontend/src/lib/components/BlockModal.svelte`
- Create: `frontend/src/lib/components/StatsPanel.svelte`
- Create: `frontend/src/lib/components/ActivityFeed.svelte`
- Create: `frontend/src/routes/+page.svelte`

- [ ] **Step 1: Canvas.svelte component**

```svelte
<!-- frontend/src/lib/components/Canvas.svelte -->
<script lang="ts">
  import { onMount, onDestroy } from 'svelte';
  import { CanvasEngine } from '$lib/canvas/CanvasEngine';
  import { canvasStore } from '$lib/stores/canvas.store';
  import { purchaseStore } from '$lib/stores/purchase.store';
  import { pixelService } from '$lib/services/pixel.service';
  import type { CanvasBlock, SelectionRect } from '$lib/types/canvas.types';

  export let onHover: (block: CanvasBlock | null, x: number, y: number) => void = () => {};
  export let onBlockClick: (block: CanvasBlock) => void = () => {};
  export let selectionMode = false;

  let canvasEl: HTMLCanvasElement;
  let engine: CanvasEngine | null = null;

  $: if (engine) {
    if (selectionMode) {
      engine.enableSelection((rect: SelectionRect) => handleSelection(rect));
    } else {
      engine.disableSelection();
    }
  }

  async function handleSelection(rect: SelectionRect) {
    const validation = await pixelService.validate(rect.x, rect.y, rect.width, rect.height);
    if (validation.isAvailable) {
      purchaseStore.setSelection(rect, validation.price);
    } else {
      purchaseStore.setError(validation.conflictReason ?? 'Area not available');
    }
  }

  onMount(() => {
    engine = new CanvasEngine(canvasEl, {
      onHover,
      onBlockClick,
      onSelect: () => {},
      onViewportChange: (bounds) => canvasStore.setViewport(bounds),
    });
    engine.centerCanvas();
  });

  onDestroy(() => engine?.destroy());

  // React to new blocks added via SignalR
  $: if (engine && $canvasStore.blocks.size > 0) {
    // Engine manages its own rendering state
  }
</script>

<canvas bind:this={canvasEl} class="w-full h-full block" />
```

- [ ] **Step 2: BlockTooltip**

```svelte
<!-- frontend/src/lib/components/BlockTooltip.svelte -->
<script lang="ts">
  export let block: { title: string; ownerUsername: string; url: string | null } | null = null;
  export let x = 0;
  export let y = 0;
</script>

{#if block}
  <div
    class="fixed z-50 glass rounded-lg px-3 py-2 text-sm pointer-events-none shadow-lg border border-accent-indigo/20"
    style="left: {x + 12}px; top: {y - 8}px; max-width: 200px;"
  >
    <p class="font-semibold text-white truncate">{block.title}</p>
    <p class="text-slate-400 text-xs">@{block.ownerUsername}</p>
    {#if block.url}
      <p class="text-accent-indigo text-xs truncate mt-0.5">{block.url}</p>
    {/if}
  </div>
{/if}
```

- [ ] **Step 3: StatsPanel**

```svelte
<!-- frontend/src/lib/components/StatsPanel.svelte -->
<script lang="ts">
  import { realtimeStore } from '$lib/stores/realtime.store';
  import { onMount } from 'svelte';
  import { apiClient } from '$lib/services/api.client';

  onMount(async () => {
    try {
      const stats = await apiClient.get<any>('/api/v1/admin/stats');
      realtimeStore.update(s => ({ ...s, stats }));
    } catch {}
  });
</script>

<div class="glass rounded-xl p-4 space-y-3 min-w-[180px]">
  <h3 class="text-xs font-semibold text-slate-400 uppercase tracking-wider">Live Stats</h3>
  {#if $realtimeStore.stats}
    <div class="space-y-2">
      <div>
        <p class="text-2xl font-bold text-accent-indigo">{$realtimeStore.stats.totalBlocksSold}</p>
        <p class="text-xs text-slate-400">blocks sold</p>
      </div>
      <div>
        <p class="text-2xl font-bold text-accent-violet">{$realtimeStore.stats.totalPixelsSold.toLocaleString()}</p>
        <p class="text-xs text-slate-400">pixels claimed</p>
      </div>
    </div>
  {:else}
    <p class="text-slate-500 text-sm">Loading...</p>
  {/if}
</div>
```

- [ ] **Step 4: ActivityFeed**

```svelte
<!-- frontend/src/lib/components/ActivityFeed.svelte -->
<script lang="ts">
  import { realtimeStore } from '$lib/stores/realtime.store';
</script>

<div class="glass rounded-xl p-4 space-y-2 max-h-64 overflow-y-auto min-w-[220px]">
  <h3 class="text-xs font-semibold text-slate-400 uppercase tracking-wider">Recent Purchases</h3>
  {#each $realtimeStore.recentPurchases as block (block.id)}
    <div class="flex items-center gap-2 py-1 border-b border-border/50">
      {#if block.imageUrl}
        <img src={block.imageUrl} alt={block.title} class="w-8 h-8 rounded object-cover" />
      {:else}
        <div class="w-8 h-8 rounded bg-accent-indigo/20" />
      {/if}
      <div class="min-w-0">
        <p class="text-xs text-white truncate">{block.title}</p>
        <p class="text-xs text-slate-400">@{block.ownerUsername}</p>
      </div>
    </div>
  {:else}
    <p class="text-slate-500 text-xs">No purchases yet</p>
  {/each}
</div>
```

- [ ] **Step 5: BlockModal**

```svelte
<!-- frontend/src/lib/components/BlockModal.svelte -->
<script lang="ts">
  import type { CanvasBlock } from '$lib/types/canvas.types';
  export let block: CanvasBlock | null = null;
  export let onClose: () => void = () => {};

  function handleExternalLink() {
    if (block?.url) window.open(block.url, '_blank', 'noopener,noreferrer');
  }
</script>

{#if block}
  <div class="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-sm" on:click|self={onClose}>
    <div class="glass rounded-2xl p-6 max-w-sm w-full mx-4 space-y-4 border border-accent-indigo/30">
      {#if block.imageUrl}
        <img src={block.imageUrl} alt={block.title} class="w-full rounded-xl object-cover max-h-48" />
      {/if}
      <div>
        <h2 class="text-lg font-bold text-white">{block.title}</h2>
        <p class="text-sm text-slate-400">@{block.ownerUsername}</p>
        <p class="text-xs text-slate-500 mt-1">{block.width}×{block.height} px at ({block.x}, {block.y})</p>
      </div>
      <div class="flex gap-2">
        {#if block.url}
          <button
            on:click={handleExternalLink}
            class="flex-1 py-2 text-sm bg-accent-indigo hover:bg-accent-indigo/80 text-white rounded-lg transition-colors"
          >Visit →</button>
        {/if}
        <button
          on:click={onClose}
          class="flex-1 py-2 text-sm border border-border text-slate-400 hover:text-white rounded-lg transition-colors"
        >Close</button>
      </div>
    </div>
  </div>
{/if}
```

- [ ] **Step 6: Main page**

```svelte
<!-- frontend/src/routes/+page.svelte -->
<script lang="ts">
  import Canvas from '$lib/components/Canvas.svelte';
  import BlockTooltip from '$lib/components/BlockTooltip.svelte';
  import BlockModal from '$lib/components/BlockModal.svelte';
  import StatsPanel from '$lib/components/StatsPanel.svelte';
  import ActivityFeed from '$lib/components/ActivityFeed.svelte';
  import type { CanvasBlock } from '$lib/types/canvas.types';

  let hoveredBlock: CanvasBlock | null = null;
  let tooltipX = 0;
  let tooltipY = 0;
  let selectedBlock: CanvasBlock | null = null;

  function handleHover(block: CanvasBlock | null, x: number, y: number) {
    hoveredBlock = block;
    tooltipX = x;
    tooltipY = y;
  }
</script>

<svelte:head>
  <title>Pixelistan — Buy your pixel on the internet</title>
  <meta name="description" content="Own a piece of internet history. Buy pixels on the world's collaborative canvas." />
</svelte:head>

<div class="fixed inset-0 top-14 flex">
  <!-- Canvas fills the screen -->
  <div class="flex-1 relative">
    <Canvas
      onHover={handleHover}
      onBlockClick={(b) => (selectedBlock = b)}
    />

    <!-- Animated background grid overlay (decorative) -->
    <div class="absolute inset-0 pointer-events-none"
      style="background-image: radial-gradient(circle at 50% 0%, rgba(99,102,241,0.08) 0%, transparent 60%);" />
  </div>

  <!-- Sidebar -->
  <div class="hidden lg:flex flex-col gap-4 p-4 w-64 overflow-y-auto border-l border-border/40">
    <div class="space-y-2">
      <h1 class="text-xl font-bold text-white">Pixelistan</h1>
      <p class="text-xs text-slate-400">Own a piece of the internet. 1000×1000 pixels. Forever.</p>
      <a
        href="/buy"
        class="block w-full py-2 text-center text-sm font-semibold bg-gradient-to-r from-accent-indigo to-accent-violet text-white rounded-lg hover:opacity-90 transition-opacity"
      >Buy Pixels →</a>
    </div>
    <StatsPanel />
    <ActivityFeed />
  </div>
</div>

<!-- Mobile CTA -->
<div class="lg:hidden fixed bottom-4 right-4 z-40">
  <a
    href="/buy"
    class="px-5 py-3 text-sm font-semibold bg-gradient-to-r from-accent-indigo to-accent-violet text-white rounded-full shadow-lg hover:opacity-90 transition-opacity"
  >Buy Pixels →</a>
</div>

<BlockTooltip block={hoveredBlock} x={tooltipX} y={tooltipY} />
<BlockModal block={selectedBlock} onClose={() => (selectedBlock = null)} />
```

- [ ] **Step 7: Verify page renders**

```bash
cd /Users/cursed/Projects/Pixelistan/frontend && npm run dev
```

Open `http://localhost:5173` — canvas renders, sidebar shows stats. Stop with Ctrl+C.

- [ ] **Step 8: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/lib/components/ frontend/src/routes/+page.svelte
git commit -m "feat: implement main canvas page with PixiJS, tooltip, modal, stats sidebar"
```

---

### Task 6: Auth pages

**Files:**
- Create: `frontend/src/routes/auth/login/+page.svelte`
- Create: `frontend/src/routes/auth/register/+page.svelte`

- [ ] **Step 1: Login page**

```svelte
<!-- frontend/src/routes/auth/login/+page.svelte -->
<script lang="ts">
  import { authService } from '$lib/services/auth.service';
  import { goto } from '$app/navigation';
  import { isAuthenticated } from '$lib/stores/auth.store';

  let email = '';
  let password = '';
  let error = '';
  let loading = false;

  if ($isAuthenticated) goto('/');

  async function handleSubmit() {
    loading = true;
    error = '';
    try {
      await authService.login(email, password);
      goto('/');
    } catch (e: any) {
      error = e.message;
    } finally {
      loading = false;
    }
  }
</script>

<svelte:head><title>Login — Pixelistan</title></svelte:head>

<div class="min-h-screen flex items-center justify-center px-4">
  <div class="w-full max-w-sm glass rounded-2xl p-8 space-y-6 border border-accent-indigo/20">
    <div>
      <h1 class="text-2xl font-bold text-white">Welcome back</h1>
      <p class="text-slate-400 text-sm mt-1">Sign in to your account</p>
    </div>

    {#if error}
      <div class="bg-red-500/10 border border-red-500/30 rounded-lg px-3 py-2 text-sm text-red-400">{error}</div>
    {/if}

    <form on:submit|preventDefault={handleSubmit} class="space-y-4">
      <div>
        <label class="block text-sm text-slate-400 mb-1">Email</label>
        <input bind:value={email} type="email" required
          class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo transition-colors" />
      </div>
      <div>
        <label class="block text-sm text-slate-400 mb-1">Password</label>
        <input bind:value={password} type="password" required
          class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo transition-colors" />
      </div>
      <button type="submit" disabled={loading}
        class="w-full py-2.5 bg-accent-indigo hover:bg-accent-indigo/80 disabled:opacity-50 text-white text-sm font-semibold rounded-lg transition-colors">
        {loading ? 'Signing in...' : 'Sign in'}
      </button>
    </form>

    <p class="text-center text-sm text-slate-400">
      No account? <a href="/auth/register" class="text-accent-indigo hover:underline">Register</a>
    </p>
  </div>
</div>
```

- [ ] **Step 2: Register page**

```svelte
<!-- frontend/src/routes/auth/register/+page.svelte -->
<script lang="ts">
  import { authService } from '$lib/services/auth.service';
  import { goto } from '$app/navigation';

  let email = '';
  let username = '';
  let password = '';
  let error = '';
  let loading = false;

  async function handleSubmit() {
    loading = true;
    error = '';
    try {
      await authService.register(email, username, password);
      goto('/');
    } catch (e: any) {
      error = e.message;
    } finally {
      loading = false;
    }
  }
</script>

<svelte:head><title>Register — Pixelistan</title></svelte:head>

<div class="min-h-screen flex items-center justify-center px-4">
  <div class="w-full max-w-sm glass rounded-2xl p-8 space-y-6 border border-accent-indigo/20">
    <div>
      <h1 class="text-2xl font-bold text-white">Create account</h1>
      <p class="text-slate-400 text-sm mt-1">Join Pixelistan and claim your pixels</p>
    </div>

    {#if error}
      <div class="bg-red-500/10 border border-red-500/30 rounded-lg px-3 py-2 text-sm text-red-400">{error}</div>
    {/if}

    <form on:submit|preventDefault={handleSubmit} class="space-y-4">
      <div>
        <label class="block text-sm text-slate-400 mb-1">Email</label>
        <input bind:value={email} type="email" required
          class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo transition-colors" />
      </div>
      <div>
        <label class="block text-sm text-slate-400 mb-1">Username</label>
        <input bind:value={username} type="text" required minlength="3" maxlength="50" pattern="[a-zA-Z0-9_]+"
          class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo transition-colors" />
        <p class="text-xs text-slate-500 mt-1">Letters, numbers, underscores only</p>
      </div>
      <div>
        <label class="block text-sm text-slate-400 mb-1">Password</label>
        <input bind:value={password} type="password" required minlength="8"
          class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo transition-colors" />
      </div>
      <button type="submit" disabled={loading}
        class="w-full py-2.5 bg-gradient-to-r from-accent-indigo to-accent-violet hover:opacity-90 disabled:opacity-50 text-white text-sm font-semibold rounded-lg transition-opacity">
        {loading ? 'Creating account...' : 'Create account'}
      </button>
    </form>

    <p class="text-center text-sm text-slate-400">
      Already have an account? <a href="/auth/login" class="text-accent-indigo hover:underline">Sign in</a>
    </p>
  </div>
</div>
```

- [ ] **Step 3: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/routes/auth/
git commit -m "feat: add login and register pages"
```

---

### Task 7: Purchase wizard

**Files:**
- Create: `frontend/src/lib/components/PurchaseWizard.svelte`
- Create: `frontend/src/routes/buy/+page.svelte`

- [ ] **Step 1: PurchaseWizard component**

```svelte
<!-- frontend/src/lib/components/PurchaseWizard.svelte -->
<script lang="ts">
  import { purchaseStore } from '$lib/stores/purchase.store';
  import { uploadService } from '$lib/services/upload.service';
  import { pixelService } from '$lib/services/pixel.service';
  import { isAuthenticated } from '$lib/stores/auth.store';
  import { goto } from '$app/navigation';

  let fileInput: HTMLInputElement;
  let uploading = false;
  let purchasing = false;

  async function handleFileUpload(e: Event) {
    const file = (e.target as HTMLInputElement).files?.[0];
    if (!file) return;
    uploading = true;
    try {
      const result = await uploadService.upload(file);
      purchaseStore.setUpload(result.uploadId, result.url);
    } catch (err: any) {
      purchaseStore.setError(err.message);
    } finally {
      uploading = false;
    }
  }

  async function handlePurchase() {
    if (!$purchaseStore.selection || !$purchaseStore.uploadId) return;
    purchasing = true;
    try {
      await pixelService.purchase(
        $purchaseStore.selection.x,
        $purchaseStore.selection.y,
        $purchaseStore.selection.width,
        $purchaseStore.selection.height,
        $purchaseStore.title,
        $purchaseStore.url || null,
        $purchaseStore.uploadId
      );
      purchaseStore.setSuccess();
    } catch (err: any) {
      purchaseStore.setError(err.message);
    } finally {
      purchasing = false;
    }
  }
</script>

{#if $purchaseStore.step === 'idle'}
  <div class="text-center space-y-4">
    <p class="text-slate-400">Select an area on the canvas to start</p>
    <button
      on:click={() => { if (!$isAuthenticated) goto('/auth/login'); else purchaseStore.startSelection(); }}
      class="px-6 py-3 bg-gradient-to-r from-accent-indigo to-accent-violet text-white font-semibold rounded-xl hover:opacity-90 transition-opacity"
    >Select Area on Canvas</button>
  </div>

{:else if $purchaseStore.step === 'selecting'}
  <div class="text-center space-y-3">
    <div class="inline-block w-3 h-3 bg-accent-indigo rounded-full animate-pulse" />
    <p class="text-white font-medium">Drag on the canvas to select your area</p>
    <p class="text-slate-400 text-sm">Snap to 10px grid · Green = available · Red = taken</p>
    <button on:click={() => purchaseStore.reset()} class="text-sm text-slate-500 hover:text-slate-300">Cancel</button>
  </div>

{:else if $purchaseStore.step === 'details'}
  <div class="space-y-4">
    <div class="glass rounded-xl p-3 text-sm">
      <p class="text-slate-400">Selected: <span class="text-white">{$purchaseStore.selection?.width}×{$purchaseStore.selection?.height}px</span>
      at <span class="text-white">({$purchaseStore.selection?.x}, {$purchaseStore.selection?.y})</span></p>
      <p class="text-accent-indigo font-semibold text-lg mt-1">₽{$purchaseStore.price?.toFixed(2)}</p>
    </div>

    <div>
      <label class="block text-sm text-slate-400 mb-1">Title *</label>
      <input bind:value={$purchaseStore.title} type="text" maxlength="100" required
        class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo" />
    </div>

    <div>
      <label class="block text-sm text-slate-400 mb-1">Link (optional)</label>
      <input bind:value={$purchaseStore.url} type="url"
        class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo" />
    </div>

    <div>
      <label class="block text-sm text-slate-400 mb-1">Image * (max 5MB, JPG/PNG/WebP)</label>
      <input bind:this={fileInput} type="file" accept="image/jpeg,image/png,image/webp" on:change={handleFileUpload} class="hidden" />
      {#if $purchaseStore.uploadUrl}
        <div class="flex items-center gap-3">
          <img src={$purchaseStore.uploadUrl} alt="Preview" class="w-16 h-16 rounded-lg object-cover border border-border" />
          <button on:click={() => fileInput.click()} class="text-sm text-accent-indigo hover:underline">Change</button>
        </div>
      {:else}
        <button
          on:click={() => fileInput.click()}
          disabled={uploading}
          class="w-full py-8 border-2 border-dashed border-border rounded-xl text-slate-400 hover:border-accent-indigo/50 hover:text-slate-300 transition-colors text-sm"
        >{uploading ? 'Uploading...' : 'Click to upload image'}</button>
      {/if}
    </div>

    {#if $purchaseStore.error}
      <p class="text-red-400 text-sm">{$purchaseStore.error}</p>
    {/if}

    <div class="flex gap-2">
      <button on:click={() => purchaseStore.reset()} class="flex-1 py-2 border border-border text-slate-400 rounded-lg text-sm hover:text-white transition-colors">Back</button>
      <button
        on:click={() => {
          if ($purchaseStore.title && $purchaseStore.uploadId)
            purchaseStore.setDetails($purchaseStore.title, $purchaseStore.url);
        }}
        disabled={!$purchaseStore.title || !$purchaseStore.uploadId || uploading}
        class="flex-1 py-2 bg-accent-indigo hover:bg-accent-indigo/80 disabled:opacity-50 text-white rounded-lg text-sm font-medium transition-colors"
      >Continue →</button>
    </div>
  </div>

{:else if $purchaseStore.step === 'confirming'}
  <div class="space-y-4">
    <h3 class="font-semibold text-white">Confirm Purchase</h3>
    <div class="glass rounded-xl p-4 space-y-2 text-sm">
      {#if $purchaseStore.uploadUrl}
        <img src={$purchaseStore.uploadUrl} alt="Preview" class="w-full rounded-lg object-cover max-h-32 mb-3" />
      {/if}
      <p><span class="text-slate-400">Title:</span> <span class="text-white">{$purchaseStore.title}</span></p>
      {#if $purchaseStore.url}<p><span class="text-slate-400">Link:</span> <span class="text-accent-indigo truncate">{$purchaseStore.url}</span></p>{/if}
      <p><span class="text-slate-400">Size:</span> <span class="text-white">{$purchaseStore.selection?.width}×{$purchaseStore.selection?.height}px</span></p>
      <p class="text-lg font-bold text-accent-indigo">₽{$purchaseStore.price?.toFixed(2)}</p>
    </div>

    {#if $purchaseStore.error}
      <p class="text-red-400 text-sm">{$purchaseStore.error}</p>
    {/if}

    <div class="flex gap-2">
      <button on:click={() => purchaseStore.setDetails($purchaseStore.title, $purchaseStore.url)} class="flex-1 py-2 border border-border text-slate-400 rounded-lg text-sm hover:text-white">Back</button>
      <button
        on:click={handlePurchase}
        disabled={purchasing}
        class="flex-1 py-2.5 bg-gradient-to-r from-accent-indigo to-accent-violet disabled:opacity-50 text-white rounded-lg text-sm font-semibold hover:opacity-90 transition-opacity"
      >{purchasing ? 'Processing...' : 'Pay ₽' + $purchaseStore.price?.toFixed(2)}</button>
    </div>
  </div>

{:else if $purchaseStore.step === 'success'}
  <div class="text-center space-y-4 py-4">
    <div class="text-5xl">🎉</div>
    <h3 class="text-xl font-bold text-white">Purchase Complete!</h3>
    <p class="text-slate-400 text-sm">Your block will appear on the canvas after moderation (usually instant).</p>
    <div class="flex gap-2">
      <button on:click={() => purchaseStore.reset()} class="flex-1 py-2 border border-border text-slate-400 rounded-lg text-sm hover:text-white">Buy More</button>
      <a href="/" class="flex-1 py-2 text-center bg-accent-indigo text-white rounded-lg text-sm font-medium hover:bg-accent-indigo/80">View Canvas</a>
    </div>
  </div>
{/if}
```

- [ ] **Step 2: Buy page**

```svelte
<!-- frontend/src/routes/buy/+page.svelte -->
<script lang="ts">
  import Canvas from '$lib/components/Canvas.svelte';
  import PurchaseWizard from '$lib/components/PurchaseWizard.svelte';
  import { purchaseStore } from '$lib/stores/purchase.store';

  $: selectionMode = $purchaseStore.step === 'selecting';
</script>

<svelte:head><title>Buy Pixels — Pixelistan</title></svelte:head>

<div class="fixed inset-0 top-14 flex">
  <div class="flex-1 relative">
    <Canvas {selectionMode} />
  </div>

  <div class="w-80 border-l border-border/40 overflow-y-auto">
    <div class="p-6">
      <h1 class="text-xl font-bold text-white mb-1">Buy Pixels</h1>
      <p class="text-slate-400 text-sm mb-6">Select your area and claim your spot</p>
      <PurchaseWizard />
    </div>
  </div>
</div>
```

- [ ] **Step 3: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/lib/components/PurchaseWizard.svelte frontend/src/routes/buy/
git commit -m "feat: implement purchase wizard with multi-step flow"
```

---

### Task 8: Profile page and block detail (SSR)

**Files:**
- Create: `frontend/src/routes/profile/+page.svelte`
- Create: `frontend/src/routes/block/[id]/+page.svelte`
- Create: `frontend/src/routes/block/[id]/+page.server.ts`

- [ ] **Step 1: Profile page**

```svelte
<!-- frontend/src/routes/profile/+page.svelte -->
<script lang="ts">
  import { onMount } from 'svelte';
  import { currentUser, isAuthenticated } from '$lib/stores/auth.store';
  import { apiClient } from '$lib/services/api.client';
  import { goto } from '$app/navigation';
  import type { PixelBlock } from '$lib/types/api.types';

  let blocks: PixelBlock[] = [];
  let loading = true;

  if (!$isAuthenticated) goto('/auth/login');

  onMount(async () => {
    try {
      blocks = await apiClient.get<PixelBlock[]>('/api/v1/users/me/pixels');
    } finally {
      loading = false;
    }
  });
</script>

<svelte:head><title>Profile — Pixelistan</title></svelte:head>

<div class="max-w-4xl mx-auto px-4 py-8">
  <div class="glass rounded-2xl p-6 mb-8 border border-accent-indigo/20">
    <h1 class="text-2xl font-bold text-white">@{$currentUser?.username}</h1>
    <p class="text-slate-400 text-sm">{$currentUser?.email}</p>
    <p class="text-xs text-slate-500 mt-1">Member since {new Date($currentUser?.createdAt ?? '').toLocaleDateString('ru-RU')}</p>
  </div>

  <h2 class="text-lg font-semibold text-white mb-4">My Pixels ({blocks.length})</h2>

  {#if loading}
    <p class="text-slate-400">Loading...</p>
  {:else if blocks.length === 0}
    <div class="text-center py-12 text-slate-400">
      <p>No pixels yet.</p>
      <a href="/buy" class="mt-2 inline-block text-accent-indigo hover:underline">Buy your first block →</a>
    </div>
  {:else}
    <div class="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 gap-4">
      {#each blocks as block}
        <a href="/block/{block.id}" class="glass rounded-xl overflow-hidden hover:border-accent-indigo/40 border border-border/40 transition-colors">
          {#if block.imageUrl}
            <img src={block.imageUrl} alt={block.title} class="w-full aspect-square object-cover" />
          {:else}
            <div class="w-full aspect-square bg-surface flex items-center justify-center">
              <span class="text-slate-500 text-xs">{block.width}×{block.height}</span>
            </div>
          {/if}
          <div class="p-2">
            <p class="text-xs text-white truncate">{block.title}</p>
            <p class="text-xs text-slate-500">{block.status}</p>
          </div>
        </a>
      {/each}
    </div>
  {/if}
</div>
```

- [ ] **Step 2: Block detail SSR page**

```typescript
// frontend/src/routes/block/[id]/+page.server.ts
import type { PageServerLoad } from './$types';

export const load: PageServerLoad = async ({ params, fetch }) => {
  const apiBase = process.env.PUBLIC_API_URL ?? 'http://backend:8080';
  const res = await fetch(`${apiBase}/api/v1/pixels/${params.id}`);
  if (!res.ok) return { block: null };
  const block = await res.json();
  return { block };
};
```

```svelte
<!-- frontend/src/routes/block/[id]/+page.svelte -->
<script lang="ts">
  import type { PageData } from './$types';
  export let data: PageData;
  const { block } = data;
</script>

<svelte:head>
  {#if block}
    <title>{block.title} — Pixelistan</title>
    <meta name="description" content="Pixel block owned by @{block.ownerUsername} on Pixelistan" />
    <meta property="og:title" content={block.title} />
    <meta property="og:description" content="Pixel block on Pixelistan — {block.width}×{block.height}px" />
    {#if block.imageUrl}<meta property="og:image" content={block.imageUrl} />{/if}
  {/if}
</svelte:head>

<div class="max-w-lg mx-auto px-4 py-16">
  {#if block}
    <div class="glass rounded-2xl overflow-hidden border border-accent-indigo/20">
      {#if block.imageUrl}
        <img src={block.imageUrl} alt={block.title} class="w-full aspect-square object-cover" />
      {/if}
      <div class="p-6 space-y-4">
        <div>
          <h1 class="text-2xl font-bold text-white">{block.title}</h1>
          <p class="text-slate-400">@{block.ownerUsername}</p>
        </div>
        <div class="grid grid-cols-2 gap-3 text-sm">
          <div class="bg-surface rounded-lg p-3">
            <p class="text-slate-400">Size</p>
            <p class="text-white font-medium">{block.width}×{block.height}px</p>
          </div>
          <div class="bg-surface rounded-lg p-3">
            <p class="text-slate-400">Position</p>
            <p class="text-white font-medium">({block.x}, {block.y})</p>
          </div>
          <div class="bg-surface rounded-lg p-3">
            <p class="text-slate-400">Views</p>
            <p class="text-white font-medium">{block.views}</p>
          </div>
          <div class="bg-surface rounded-lg p-3">
            <p class="text-slate-400">Purchased</p>
            <p class="text-white font-medium">{new Date(block.createdAt).toLocaleDateString('ru-RU')}</p>
          </div>
        </div>
        {#if block.url}
          <a
            href={block.url}
            target="_blank"
            rel="noopener noreferrer"
            class="block w-full py-2.5 text-center bg-accent-indigo hover:bg-accent-indigo/80 text-white font-medium rounded-xl transition-colors"
          >Visit {block.url} →</a>
        {/if}
        <a href="/" class="block text-center text-sm text-slate-400 hover:text-slate-300">← Back to canvas</a>
      </div>
    </div>
  {:else}
    <p class="text-center text-slate-400">Block not found.</p>
  {/if}
</div>
```

- [ ] **Step 3: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/routes/profile/ frontend/src/routes/block/
git commit -m "feat: add profile page and SSR block detail page with OpenGraph"
```

---

### Task 9: Admin panel

**Files:**
- Create: `frontend/src/lib/components/admin/BlockCard.svelte`
- Create: `frontend/src/lib/components/admin/StatsCard.svelte`
- Create: `frontend/src/routes/admin/+page.svelte`

- [ ] **Step 1: Admin BlockCard**

```svelte
<!-- frontend/src/lib/components/admin/BlockCard.svelte -->
<script lang="ts">
  import { apiClient } from '$lib/services/api.client';
  import type { PixelBlock } from '$lib/types/api.types';

  export let block: PixelBlock;
  export let onModerate: () => void = () => {};

  let loading = false;

  async function moderate(action: 'approve' | 'reject') {
    loading = true;
    try {
      await apiClient.patch(`/api/v1/admin/pixels/${block.id}/moderate`, { action });
      onModerate();
    } finally {
      loading = false;
    }
  }
</script>

<div class="glass rounded-xl overflow-hidden border border-border/40">
  {#if block.imageUrl}
    <img src={block.imageUrl} alt={block.title} class="w-full h-32 object-cover" />
  {:else}
    <div class="w-full h-32 bg-surface flex items-center justify-center text-slate-500 text-xs">{block.width}×{block.height}</div>
  {/if}
  <div class="p-3 space-y-2">
    <p class="text-sm text-white font-medium truncate">{block.title}</p>
    <p class="text-xs text-slate-400">@{block.ownerUsername}</p>
    {#if block.url}<p class="text-xs text-accent-indigo truncate">{block.url}</p>{/if}
    <p class="text-xs text-slate-500">{block.width}×{block.height} at ({block.x},{block.y})</p>
    {#if block.status === 'PendingModeration'}
      <div class="flex gap-1.5">
        <button
          on:click={() => moderate('approve')}
          disabled={loading}
          class="flex-1 py-1.5 text-xs bg-green-600 hover:bg-green-500 disabled:opacity-50 text-white rounded-lg transition-colors"
        >Approve</button>
        <button
          on:click={() => moderate('reject')}
          disabled={loading}
          class="flex-1 py-1.5 text-xs bg-red-600 hover:bg-red-500 disabled:opacity-50 text-white rounded-lg transition-colors"
        >Reject</button>
      </div>
    {:else}
      <span class="inline-block text-xs px-2 py-0.5 rounded-full"
        class:bg-green-500={block.status === 'Active'}
        class:bg-red-500={block.status === 'Rejected'}
        class:text-white={true}
      >{block.status}</span>
    {/if}
  </div>
</div>
```

- [ ] **Step 2: Admin page**

```svelte
<!-- frontend/src/routes/admin/+page.svelte -->
<script lang="ts">
  import { onMount } from 'svelte';
  import { currentUser, isAuthenticated } from '$lib/stores/auth.store';
  import { apiClient } from '$lib/services/api.client';
  import { goto } from '$app/navigation';
  import BlockCard from '$lib/components/admin/BlockCard.svelte';
  import type { PixelBlock, Stats } from '$lib/types/api.types';

  if (!$isAuthenticated || $currentUser?.role !== 'Admin') goto('/');

  let blocks: PixelBlock[] = [];
  let stats: Stats | null = null;
  let filter = 'pending';
  let loading = true;

  async function loadBlocks() {
    loading = true;
    try {
      blocks = await apiClient.get<PixelBlock[]>(`/api/v1/admin/pixels?status=${filter}&page=1&pageSize=50`);
    } finally {
      loading = false;
    }
  }

  async function loadStats() {
    stats = await apiClient.get<Stats>('/api/v1/admin/stats');
  }

  onMount(() => { loadBlocks(); loadStats(); });
  $: filter, loadBlocks();
</script>

<svelte:head><title>Admin — Pixelistan</title></svelte:head>

<div class="max-w-6xl mx-auto px-4 py-8">
  <h1 class="text-2xl font-bold text-white mb-6">Admin Panel</h1>

  {#if stats}
    <div class="grid grid-cols-2 sm:grid-cols-4 gap-4 mb-8">
      <div class="glass rounded-xl p-4">
        <p class="text-2xl font-bold text-accent-indigo">{stats.totalBlocksSold}</p>
        <p class="text-xs text-slate-400">Blocks sold</p>
      </div>
      <div class="glass rounded-xl p-4">
        <p class="text-2xl font-bold text-accent-violet">{stats.totalPixelsSold.toLocaleString()}</p>
        <p class="text-xs text-slate-400">Pixels claimed</p>
      </div>
    </div>
  {/if}

  <div class="flex gap-2 mb-6">
    {#each ['pending', 'active', 'rejected'] as f}
      <button
        on:click={() => (filter = f)}
        class="px-4 py-1.5 text-sm rounded-lg border transition-colors capitalize"
        class:border-accent-indigo={filter === f}
        class:text-accent-indigo={filter === f}
        class:border-border={filter !== f}
        class:text-slate-400={filter !== f}
      >{f}</button>
    {/each}
  </div>

  {#if loading}
    <p class="text-slate-400">Loading...</p>
  {:else if blocks.length === 0}
    <p class="text-slate-400">No blocks with status "{filter}"</p>
  {:else}
    <div class="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-5 gap-4">
      {#each blocks as block (block.id)}
        <BlockCard {block} onModerate={loadBlocks} />
      {/each}
    </div>
  {/if}
</div>
```

- [ ] **Step 3: Final TypeScript check**

```bash
cd /Users/cursed/Projects/Pixelistan/frontend && npm run check
```

Expected: No errors.

- [ ] **Step 4: Commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add frontend/src/lib/components/admin/ frontend/src/routes/admin/
git commit -m "feat: implement admin panel with moderation and stats"
```

---

### Task 10: End-to-end smoke test

- [ ] **Step 1: Start full stack**

```bash
cd /Users/cursed/Projects/Pixelistan
docker compose -f docker-compose.dev.yml --env-file .env up -d postgres redis minio
cd backend && dotnet run --project src/Pixelistan.Api &
cd ../frontend && npm run dev &
```

- [ ] **Step 2: Run golden path manually**

1. Open `http://localhost:5173`
2. Canvas renders with empty 1000×1000 grid
3. Click "Get Started" → register new user → redirected to canvas
4. Click "Buy Pixels →"
5. Click "Select Area on Canvas" → drag selection → green overlay appears
6. Fill title, upload image, click Continue
7. Confirm → purchase succeeds
8. Return to canvas → new block visible (after moderation)
9. Log in as admin → go to `/admin` → approve block → block appears on canvas

- [ ] **Step 3: Stop services**

```bash
kill $(lsof -ti :8080) $(lsof -ti :5173) 2>/dev/null
docker compose -f docker-compose.dev.yml down
```

- [ ] **Step 4: Final commit**

```bash
cd /Users/cursed/Projects/Pixelistan
git add -A
git commit -m "feat: complete Pixelistan MVP — full stack ready for deployment"
```

---

**Phase 3 Complete.** Full SvelteKit frontend: PixiJS canvas with ChunkLoader/LOD/QuadTree, purchase wizard, auth pages, profile, SSR block detail with OpenGraph, admin moderation panel, SignalR realtime updates.

**Deploy to VPS:**
```bash
scp .env user@your-vps:/opt/pixelistan/.env
ssh user@your-vps "cd /opt/pixelistan && docker compose -f docker-compose.prod.yml up -d"
```
