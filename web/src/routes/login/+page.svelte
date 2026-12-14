<script lang="ts">
	import { goto } from '$app/navigation';
	import { api } from '$lib/api';
	import type { AuthStatus } from '$lib/types';

	const minimumPasswordLength = 8;

	let status = $state<AuthStatus | null>(null);
	let setupToken = $state('');
	let password = $state('');
	let confirmation = $state('');
	let error = $state<string | null>(null);
	let busy = $state(false);

	const settingUp = $derived(status !== null && !status.passwordSet);

	async function load() {
		status = await api.getAuthStatus();

		if (!status.required || status.authenticated) {
			await goto('/');
		}
	}

	async function submit(event: SubmitEvent) {
		event.preventDefault();
		error = null;

		if (settingUp && password !== confirmation) {
			error = 'The two passwords do not match.';

			return;
		}

		busy = true;

		try {
			if (settingUp) {
				await api.setUpPassword(setupToken, password);
			} else {
				await api.logIn(password);
			}

			// A full load, so every part of the app starts with the new session.
			location.assign('/');
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not sign in';
			busy = false;
		}
	}

	$effect(() => {
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not reach DevHangar'));
	});
</script>

<div class="mx-auto mt-24 max-w-sm space-y-6">
	<div class="flex justify-center">
		<img src="/brand/logo-horizontal-light.svg" alt="DevHangar" class="h-10 w-auto dark:hidden" />
		<img src="/brand/logo-horizontal-dark.svg" alt="" class="hidden h-10 w-auto dark:block" />
	</div>

	{#if status}
		<form class="card preset-filled-surface-100-900 space-y-4 p-6" onsubmit={submit}>
			<h1 class="h5">{settingUp ? 'Create your password' : 'Sign in'}</h1>

			{#if settingUp}
				<p class="text-sm opacity-80">
					This is a new DevHangar. Find the setup token in the container log
					(<code>docker logs &lt;container&gt;</code>), or set <code>DEVHANGAR_ADMIN_PASSWORD</code> on the container.
				</p>
				<label class="label">
					<span class="label-text">Setup token</span>
					<input class="input" autocomplete="off" bind:value={setupToken} required />
				</label>
			{/if}

			<label class="label">
				<span class="label-text">Password</span>
				<input
					class="input"
					type="password"
					autocomplete={settingUp ? 'new-password' : 'current-password'}
					minlength={settingUp ? minimumPasswordLength : undefined}
					bind:value={password}
					required
				/>
			</label>

			{#if settingUp}
				<label class="label">
					<span class="label-text">Repeat the password</span>
					<input class="input" type="password" autocomplete="new-password" bind:value={confirmation} required />
				</label>
				<p class="text-xs opacity-70">At least {minimumPasswordLength} characters.</p>
			{/if}

			{#if error}
				<p class="text-sm text-error-500">{error}</p>
			{/if}

			<button class="btn w-full preset-filled-primary-500" type="submit" disabled={busy}>
				{settingUp ? 'Create password' : 'Sign in'}
			</button>
		</form>
	{:else if error}
		<p class="text-center text-sm text-error-500">{error}</p>
	{/if}
</div>
