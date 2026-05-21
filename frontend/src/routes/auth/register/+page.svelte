<script lang="ts">
  import { onMount } from 'svelte';
  import { authService } from '$lib/services/auth.service';
  import { goto } from '$app/navigation';
  import { isAuthenticated } from '$lib/stores/auth.store';

  let email = '';
  let username = '';
  let password = '';
  let error = '';
  let loading = false;

  onMount(() => {
    if ($isAuthenticated) void goto('/');
  });

  async function handleSubmit() {
    loading = true;
    error = '';
    try {
      await authService.register(email, username, password);
      await goto('/');
    } catch (e: unknown) {
      error = e instanceof Error ? e.message : 'Registration failed';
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
      <div role="alert" class="bg-red-500/10 border border-red-500/30 rounded-lg px-3 py-2 text-sm text-red-400">{error}</div>
    {/if}

    <form on:submit|preventDefault={handleSubmit} class="space-y-4">
      <div>
        <label for="email" class="block text-sm text-slate-400 mb-1">Email</label>
        <input id="email" bind:value={email} type="email" required autocomplete="email"
          class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo transition-colors" />
      </div>
      <div>
        <label for="username" class="block text-sm text-slate-400 mb-1">Username</label>
        <input id="username" bind:value={username} type="text" required minlength="3" maxlength="50" pattern="[a-zA-Z0-9_]+" autocomplete="username"
          class="w-full bg-surface border border-border rounded-lg px-3 py-2 text-white text-sm focus:outline-none focus:border-accent-indigo transition-colors" />
        <p class="text-xs text-slate-500 mt-1">Letters, numbers, underscores only</p>
      </div>
      <div>
        <label for="password" class="block text-sm text-slate-400 mb-1">Password</label>
        <input id="password" bind:value={password} type="password" required minlength="8" autocomplete="new-password"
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
