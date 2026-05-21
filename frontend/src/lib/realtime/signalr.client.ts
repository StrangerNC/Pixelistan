import * as signalR from '@microsoft/signalr';
import { browser } from '$app/environment';
import { get } from 'svelte/store';
import { canvasStore } from '$lib/stores/canvas.store';
import { realtimeStore } from '$lib/stores/realtime.store';
import type { PixelBlock, Stats } from '$lib/types/api.types';

const SIGNALR_URL = browser
  ? (import.meta.env.PUBLIC_SIGNALR_URL ?? 'http://localhost:8080/hubs/canvas')
  : '';

let connection: signalR.HubConnection | null = null;

async function joinCurrentViewport(conn: signalR.HubConnection) {
  const { viewport } = get(canvasStore);
  await conn.invoke('JoinViewport', viewport.x, viewport.y, viewport.width, viewport.height);
}

export function getSignalRConnection() {
  if (!browser || connection) return connection;

  connection = new signalR.HubConnectionBuilder()
    .withUrl(SIGNALR_URL)
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .build();

  connection.on('BlockPurchased', (block: PixelBlock) => {
    canvasStore.addBlock(block);
    realtimeStore.addPurchase(block);
  });

  connection.on('StatsUpdated', (stats: Stats) => {
    realtimeStore.updateStats(stats);
  });

  connection.onreconnecting(() => {
    realtimeStore.setConnected(false);
  });

  connection.onreconnected(async () => {
    realtimeStore.setConnected(true);
    await joinCurrentViewport(connection!);
  });

  connection.onclose(() => {
    realtimeStore.setConnected(false);
  });

  return connection;
}

export async function startSignalR() {
  const conn = getSignalRConnection();
  if (!conn || conn.state !== signalR.HubConnectionState.Disconnected) return;

  try {
    await conn.start();
    realtimeStore.setConnected(true);
    await joinCurrentViewport(conn);
  } catch (err) {
    console.error('SignalR connection failed:', err);
    connection = null;
  }
}

export async function stopSignalR() {
  if (connection && connection.state !== signalR.HubConnectionState.Disconnected) {
    await connection.stop();
    connection = null;
  }
}
