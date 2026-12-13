<script lang="ts">
	import { api } from '$lib/api';
	import type { SystemStatus } from '$lib/types';

	let sshHostAlias = $state('');
	let system = $state<SystemStatus | null>(null);
	let message = $state<string | null>(null);
	let error = $state<string | null>(null);

	async function load() {
		const settings = await api.getSettings();
		sshHostAlias = settings.sshHostAlias ?? '';
		system = await api.getSystem();
	}

	async function save(event: SubmitEvent) {
		event.preventDefault();
		message = null;
		error = null;

		try {
			await api.saveSettings({ sshHostAlias });
			message = 'Saved';
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not save';
		}
	}

	$effect(() => {
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not load settings'));
	});
</script>

<h1 class="h3 mb-6">Settings</h1>

<div class="grid max-w-xl gap-6">
	<form class="card preset-filled-surface-100-900 space-y-4 p-6" onsubmit={save}>
		<label class="label">
			<span class="label-text">SSH host alias</span>
			<input class="input" bind:value={sshHostAlias} placeholder="macmini" />
			<span class="text-xs opacity-70">
				The name your computers use for this host in ~/.ssh/config. Used to build the “Open in VS Code” link.
			</span>
		</label>

		{#if message}
			<p class="text-sm text-success-500">{message}</p>
		{/if}
		{#if error}
			<p class="text-sm text-error-500">{error}</p>
		{/if}

		<button class="btn preset-filled-primary-500" type="submit">Save</button>
	</form>

	{#if system}
		<section class="card preset-filled-surface-100-900 space-y-2 p-6">
			<h2 class="h5">System</h2>
			<dl class="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-sm">
				<dt class="opacity-70">Data directory</dt>
				<dd class="break-all">{system.dataDir}</dd>
				<dt class="opacity-70">Docker</dt>
				<dd>{system.dockerVersion ?? system.dockerError ?? 'unavailable'}</dd>
				<dt class="opacity-70">SSH agent</dt>
				<dd>{system.sshAgentAvailable ? 'available' : 'not available'}</dd>
			</dl>
		</section>
	{/if}
</div>
