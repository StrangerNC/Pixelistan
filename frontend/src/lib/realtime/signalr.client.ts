import * as signalR from '@microsoft/signalr';
import { browser } from '$app/environment';
import { canvasStore } from '$lib/stores/canvas.store';
import { realtimeStore } from '$lib/stores/realtime.store';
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
    realtimeStore.addPurchase(block);
  });

  connection.on('StatsUpdated', (stats: Stats) => {
    realtimeStore.updateStats(stats);
  });

  connection.onreconnecting(() => {
    realtimeStore.setConnected(false);
  });

  connection.onreconnected(() => {
    realtimeStore.setConnected(true);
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
