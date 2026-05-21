<script lang="ts">
  import { currentUser, isAuthenticated } from '$lib/stores/auth.store';
  import { authService } from '$lib/services/auth.service';
  import { goto } from '$app/navigation';

  async function handleLogout() {
    try { await authService.logout(); } finally { goto('/'); }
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
        onclick={() => { void handleLogout(); }}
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
