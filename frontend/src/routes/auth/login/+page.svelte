<script lang="ts">
  import { onMount } from 'svelte';
  import { authService } from '$lib/services/auth.service';
  import { goto } from '$app/navigation';
  import { page } from '$app/stores';
  import { isAuthenticated } from '$lib/stores/auth.store';

  let email = '';
  let password = '';
  let error = '';
  let loading = false;

  function getReturnTo(): string {
    const raw = $page.url.searchParams.get('returnTo') ?? '/';
    return raw.startsWith('/') ? raw : '/';
  }

  onMount(() => {
    if ($isAuthenticated) void goto(getReturnTo());
  });

  async function handleSubmit() {
    loading = true;
    error = '';
    try {
      await authService.login(email, password);
      await goto(getReturnTo());
    } catch (e: unknown) {
      error = e instanceof Error ? e.message : 'Login failed';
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
      <div role="alert" class="bg-red-500/10 border border-red-500/30 rounded-lg px-3 py-2 text-sm text-red-400">{error}</div>
    {/if}

    <form on:submit|preventDefault={handleSubmit} class="space-y-4">
      <div>
        <label for="email" class="block text-sm text-slate-400 mb-1">Email</label>
        <input id="email" bind:value={email} type="email" required autocomplete="email"
          class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo transition-colors" />
      </div>
      <div>
        <label for="password" class="block text-sm text-slate-400 mb-1">Password</label>
        <input id="password" bind:value={password} type="password" required autocomplete="current-password"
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
