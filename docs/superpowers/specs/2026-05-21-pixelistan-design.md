# Pixelistan — Design Spec

**Date:** 2026-05-21
**Status:** Approved
**Target:** Production MVP, RU/CIS market, real launch

---

## Overview

Pixelistan — веб-проект по продаже пикселей на общем холсте 1000×1000, вдохновлённый The Million Dollar Homepage. Пользователи покупают прямоугольные области, загружают изображение, указывают ссылку и title. Холст — интерактивная карта с zoom/pan. Реальный запуск, РФ/СНГ аудитория.

---

## Architecture: Monorepo Modular (Variant A)

Единый git-репозиторий. Backend — ASP.NET Core 9, модули изолированы через Vertical Slice + Feature Folders, общаются через MediatR. Frontend — SvelteKit в том же репо. Один `docker-compose up` для dev и prod.

---

## Repository Structure

```
pixelistan/
├── backend/
│   ├── src/
│   │   ├── Pixelistan.Api/           # Entry point, DI, middleware, Swagger
│   │   ├── Pixelistan.Domain/        # Entities, value objects, domain events
│   │   ├── Pixelistan.Application/   # CQRS handlers, interfaces, DTOs
│   │   ├── Pixelistan.Infrastructure/# EF Core, Redis, S3, SignalR hubs
│   │   └── Modules/
│   │       ├── Auth/
│   │       ├── Pixels/
│   │       ├── Uploads/
│   │       ├── Payments/
│   │       ├── Users/
│   │       └── Admin/
│   └── tests/
│       ├── Unit/
│       └── Integration/
├── frontend/
│   └── src/
│       ├── routes/
│       ├── lib/
│       │   ├── canvas/
│       │   ├── stores/
│       │   ├── services/
│       │   ├── realtime/
│       │   └── components/
│       └── styles/
├── infra/
│   ├── docker-compose.dev.yml
│   ├── docker-compose.prod.yml
│   ├── nginx/
│   └── migrations/
└── docs/
```

---

## Database Schema

PostgreSQL 16. Пиксели хранятся как прямоугольные области, не как отдельные точки.

```sql
users (
  id uuid PK,
  email text UNIQUE NOT NULL,
  username text UNIQUE NOT NULL,
  password_hash text NOT NULL,
  role text NOT NULL DEFAULT 'user',  -- user | admin
  is_banned bool NOT NULL DEFAULT false,
  created_at timestamptz NOT NULL DEFAULT now()
)

pixel_blocks (
  id uuid PK,
  owner_id uuid FK users,
  x int NOT NULL,
  y int NOT NULL,
  width int NOT NULL,
  height int NOT NULL,
  title text NOT NULL,
  url text,
  image_url text,
  status text NOT NULL DEFAULT 'pending_moderation',
  -- pending_moderation | active | rejected | removed
  purchase_price numeric(10,2) NOT NULL,
  views int NOT NULL DEFAULT 0,
  clicks int NOT NULL DEFAULT 0,
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now()
)
-- Index: (x, y), (x, y, width, height) для spatial queries
-- Overlap check: NOT (x2 < x1 OR x1 > x2+w2 OR y2 < y1 OR y1 > y2+h2)

purchases (
  id uuid PK,
  user_id uuid FK users,
  pixel_block_id uuid FK pixel_blocks,
  amount numeric(10,2) NOT NULL,
  status text NOT NULL,  -- pending | completed | failed | refunded
  created_at timestamptz NOT NULL DEFAULT now()
)

payments (
  id uuid PK,
  purchase_id uuid FK purchases,
  provider text NOT NULL,  -- mock | yookassa | stripe
  provider_payment_id text,
  status text NOT NULL,  -- pending | completed | failed | refunded
  amount numeric(10,2) NOT NULL,
  created_at timestamptz NOT NULL DEFAULT now()
)

uploads (
  id uuid PK,
  user_id uuid FK users,
  original_url text NOT NULL,
  processed_url text,
  width int,
  height int,
  file_size bigint,
  moderation_status text NOT NULL DEFAULT 'pending',
  -- pending | approved | rejected
  created_at timestamptz NOT NULL DEFAULT now()
)

sessions (
  id uuid PK,
  user_id uuid FK users,
  refresh_token_hash text NOT NULL,
  expires_at timestamptz NOT NULL,
  created_at timestamptz NOT NULL DEFAULT now()
)

pricing_zones (
  id uuid PK,
  name text NOT NULL,
  x int NOT NULL,
  y int NOT NULL,
  width int NOT NULL,
  height int NOT NULL,
  price_multiplier numeric(4,2) NOT NULL DEFAULT 1.0
)

reports (
  id uuid PK,
  reporter_id uuid FK users,
  pixel_block_id uuid FK pixel_blocks,
  reason text NOT NULL,
  status text NOT NULL DEFAULT 'open',  -- open | resolved | dismissed
  created_at timestamptz NOT NULL DEFAULT now()
)

audit_logs (
  id uuid PK,
  actor_id uuid,
  action text NOT NULL,
  entity_type text NOT NULL,
  entity_id uuid,
  metadata jsonb,
  created_at timestamptz NOT NULL DEFAULT now()
)
```

**Dynamic pricing:** `price = base_price_per_pixel × (width × height) × zone_multiplier`

`base_price_per_pixel` — настраивается в `appsettings.json`, дефолт **1₽ за пиксель**.
Зоны хранятся в `pricing_zones`. Центр холста (400–600 по X и Y) имеет наибольший multiplier (2.0x).
Пример: блок 50×50 в центре = 1₽ × 2500 × 2.0 = **5 000₽**.

**Видимость блоков на холсте:** только блоки со статусом `active` отображаются на холсте.
Блоки в `pending_moderation`, `rejected`, `removed` — невидимы для обычных пользователей.
Администраторы видят блоки во всех статусах через admin panel.

**Транзакционный порядок покупки:**
1. `POST /pixels/validate` — проверка коллизий + расчёт цены (не изменяет БД)
2. `POST /pixels/purchase` — atomically: создать `pixel_block` (status=pending_moderation) + `purchase` (status=pending) + `payment` (status=pending) в одной DB транзакции
3. Mock payment: сразу возвращает success → `payment.status=completed`, `purchase.status=completed`
4. `IModerationService.CheckAsync(upload_id)` → если approved: `pixel_block.status=active`, SignalR broadcast
5. Если moderation rejected: `pixel_block.status=rejected`, пользователь уведомляется

---

## Backend: API Endpoints

```
POST   /api/v1/auth/register
POST   /api/v1/auth/login
POST   /api/v1/auth/refresh
POST   /api/v1/auth/logout

GET    /api/v1/pixels?x=&y=&w=&h=         # viewport query (Redis cached, TTL 30s)
GET    /api/v1/pixels/{id}
POST   /api/v1/pixels/validate             # проверка + расчёт цены
POST   /api/v1/pixels/purchase
GET    /api/v1/pixels/search?q=

POST   /api/v1/uploads
GET    /api/v1/payments/{id}/status

GET    /api/v1/users/me
GET    /api/v1/users/me/pixels

GET    /api/v1/admin/pixels?status=pending
PATCH  /api/v1/admin/pixels/{id}/moderate
POST   /api/v1/admin/users/{id}/ban
GET    /api/v1/admin/stats

GET    /health
GET    /health/ready
```

**Versioning:** `/api/v1/` prefix. Swagger на `/swagger`.

---

## Backend: CQRS Flow

```
HTTP Request → Minimal API Endpoint → MediatR → Command/Query Handler
                                                       ↓
                                               FluentValidation
                                                       ↓
                                               Domain Logic
                                                       ↓
                                     EF Core / Redis / S3 / SignalR
```

Каждый модуль — вертикальный срез: endpoint, command/query, handler, validator, DTO в одной папке.
Модули живут внутри `Pixelistan.Api` проекта как feature folders (не отдельные csproj).
Модули не импортируют друг друга — только через MediatR или интерфейсы из `Pixelistan.Application`.

---

## Backend: Abstraction Layers

```csharp
IPaymentProvider     → MockPaymentProvider (MVP) → YooKassaProvider (later)
IModerationService   → MockModerationService (MVP) → GoogleVisionProvider (later)
IStorageService      → LocalStorageService (dev) → S3StorageService (prod)
```

---

## Backend: Redis Caching

```
canvas:viewport:{x}:{y}:{w}:{h}   TTL 30s  — инвалидация при новой покупке в регионе
canvas:stats                        TTL 10s  — total sold, online users
pricing:zones                       TTL 1h   — список ценовых зон
```

---

## Backend: SignalR Hub

Hub: `/hubs/canvas`

```
Client → Server: JoinViewport(x, y, w, h)   # подписка на регион
Client → Server: LeaveViewport()
Server → Client: BlockPurchased(block)       # новый блок в регионе
Server → Client: StatsUpdated(stats)         # обновление статистики
Server → Client: UserCountUpdated(count)     # online пользователи
```

---

## Backend: Security

- **JWT:** access token 15min (Authorization header), refresh token 7d (httpOnly cookie)
- **Rate limiting** (ASP.NET Core RateLimiter):
  - `/auth/*` — 10 req/min per IP
  - `/pixels/purchase` — 5 req/min per user
  - `/uploads` — 10 req/min per user
- **Upload validation:** max 5MB, jpg/png/webp only, magic bytes check, min 10×10 / max 2000×2000
- **Secure headers:** X-Content-Type-Options, X-Frame-Options, CSP
- **Input sanitization:** FluentValidation на всех командах
- **CORS:** только разрешённые origins из конфига

---

## Frontend: Routes

```
/                    # Главная: fullscreen canvas + stats + CTA
/buy                 # Multi-step wizard: выбор → загрузка → оплата
/block/[id]          # Публичная страница блока (SSR для SEO + OpenGraph)
/profile             # Профиль + мои пиксели
/admin               # Admin panel (protected, role=admin)
/auth/login
/auth/register
```

---

## Frontend: PixiJS Canvas Engine

```
CanvasEngine
├── Viewport          # pan/zoom с инерцией (pixi-viewport)
├── SpatialIndex      # QuadTree для O(log n) поиска по координатам
├── ChunkLoader       # 10×10 chunks по 100×100px, lazy load видимых
├── BlockRenderer     # Sprite per block, texture cache, LOD
│   └── zoom > 50%: full res | zoom 20-50%: thumbnail | zoom < 20%: colored rect
├── SelectionLayer    # drag-to-select, snap to 10px grid, collision highlight
└── HoverLayer        # tooltip с title/owner при наведении
```

---

## Frontend: Svelte Stores

```typescript
canvasStore    // viewport state, loaded blocks, hover target
authStore      // user, token, isAuthenticated
purchaseStore  // selection coords, price quote, upload state, payment step
realtimeStore  // SignalR connection status, live events queue
```

---

## Frontend: Purchase Flow

```
Step 1: drag-to-select область на холсте (snap to 10px grid)
        → коллизия подсвечивается красным, свободная — зелёным
Step 2: заполнить title, url, загрузить изображение → preview
Step 3: показать цену (зона × размер × base_price)
Step 4: mock payment → success screen
Step 5: блок мгновенно появляется на холсте через SignalR
```

---

## Frontend: UI Design

- **Цветовая схема:** dark mode, bg `#0a0a0f`, neon accents `#6366f1` / `#8b5cf6`
- **Компоненты:** glassmorphism карточки (`backdrop-filter: blur(12px)`)
- **Шрифт:** Inter
- **Background:** subtle animated grid
- **Responsive:** mobile поддерживает просмотр и покупку (touch pan/zoom)

---

## Infrastructure

**Dev stack:**
- PostgreSQL 16
- Redis 7
- MinIO (S3-compatible local storage)
- ASP.NET Core (hot reload)
- SvelteKit dev server

**Prod stack:**
- PostgreSQL 16 (volume, no exposed ports)
- Redis 7 (volume, no exposed ports)
- MinIO или реальный S3
- Backend published Docker image
- Frontend built → Nginx static
- Nginx reverse proxy (SSL termination, Cloudflare compatible)

**Nginx routing:**
```
/        → SvelteKit (frontend:3000)
/api     → ASP.NET Core (backend:8080)
/hubs    → ASP.NET Core (WebSocket upgrade)
/storage → MinIO
```

**Migrations:** EF Core Migrations, отдельный `migrate` контейнер запускается при старте.

**CI/CD (GitHub Actions):**
```
push to main →
  test-backend (dotnet test)
  test-frontend (vitest)
  build (docker build + push)
  deploy (SSH → docker compose pull + up)
```

---

## SEO

- SSR страницы блоков (`/block/[id]`) с OpenGraph метатегами
- Sitemap генерация
- Структурированные данные для блоков

---

## Analytics

- Трекинг `views` и `clicks` на `pixel_blocks`
- Top viewed / trending — запросы по `views` и `clicks` за период
- Heatmap abstraction через отдельный `IAnalyticsService` (mock в MVP)

---

## Future-Ready Architecture

Архитектура готова к:
- Resale marketplace (новый модуль, новые поля в `pixel_blocks`)
- Auctions (отдельный модуль с bidding logic)
- Animated / video blocks (расширение `pixel_blocks.media_type`)
- Telegram integration (INotificationService)
- NFT-like ownership (blockchain abstraction layer)
- API для разработчиков (отдельный api-key auth)
- Clans/groups (расширение users → organizations)

---

## MVP Definition

Обязательно для запуска:
- [x] Регистрация / логин / JWT
- [x] Zoomable PixiJS canvas
- [x] Покупка области (multi-step wizard)
- [x] Загрузка изображения с валидацией
- [x] Mock payment
- [x] Realtime обновления через SignalR
- [x] Basic admin panel (moderation, ban, stats)
- [x] Responsive UI (mobile + desktop)
- [x] Docker deployment (dev + prod)
- [x] Dynamic pricing zones
- [x] AI moderation abstraction (mock)
