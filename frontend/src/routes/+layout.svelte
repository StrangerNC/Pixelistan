<script lang="ts">
  import '../app.css';
  import Navbar from '$lib/components/Navbar.svelte';
  import { onMount } from 'svelte';
  import { startSignalR, stopSignalR } from '$lib/realtime/signalr.client';

  onMount(() => {
    startSignalR();
    return () => { void stopSignalR(); };
  });
</script>

<Navbar />
<main class="min-h-screen bg-bg text-slate-200 pt-14">
  <slot />
</main>
