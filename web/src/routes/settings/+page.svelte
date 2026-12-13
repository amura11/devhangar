<script lang="ts">
	import { api } from '$lib/api';
	import type { Credential, SystemCheck, SystemStatus } from '$lib/types';

	let sshHostAlias = $state('');
	let system = $state<SystemStatus | null>(null);
	let credentials = $state<Credential[]>([]);
	let checks = $state<SystemCheck[]>([]);
	let checking = $state(false);
	let credLabel = $state('');
	let credHost = $state('github.com');
	let credUsername = $state('');
	let credToken = $state('');
	let message = $state<string | null>(null);
	let error = $state<string | null>(null);

	async function load() {
		const settings = await api.getSettings();
		sshHostAlias = settings.sshHostAlias ?? '';
		system = await api.getSystem();
		credentials = await api.listCredentials();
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

	async function addCredential(event: SubmitEvent) {
		event.preventDefault();
		error = null;

		try {
			await api.createCredential({
				label: credLabel,
				host: credHost,
				username: credUsername || undefined,
				token: credToken
			});
			credLabel = '';
			credUsername = '';
			credToken = '';
			credentials = await api.listCredentials();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not save the credential';
		}
	}

	async function removeCredential(id: string) {
		error = null;

		try {
			await api.deleteCredential(id);
			credentials = await api.listCredentials();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not delete the credential';
		}
	}

	async function runChecks() {
		checking = true;

		try {
			checks = await api.runSystemChecks();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not run the checks';
		} finally {
			checking = false;
		}
	}

	function checkClass(status: string): string {
		if (status === 'Pass') {
			return 'preset-filled-success-500';
		}

		if (status === 'Warn') {
			return 'preset-filled-warning-500';
		}

		return 'preset-filled-error-500';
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

	<section class="card preset-filled-surface-100-900 space-y-4 p-6">
		<h2 class="h5">Git credentials</h2>
		<p class="text-xs opacity-70">
			Personal access tokens are encrypted at rest and never shown again. Pick one when creating a workspace for an HTTPS repo.
		</p>

		{#if credentials.length > 0}
			<ul class="space-y-2 text-sm">
				{#each credentials as credential (credential.id)}
					<li class="flex items-center justify-between gap-2">
						<span>{credential.label} <span class="opacity-60">· {credential.host}{credential.username ? ` · ${credential.username}` : ''}</span></span>
						<button class="btn btn-sm preset-tonal-error" onclick={() => removeCredential(credential.id)}>Delete</button>
					</li>
				{/each}
			</ul>
		{/if}

		<form class="grid gap-2" onsubmit={addCredential}>
			<input class="input" placeholder="Label" bind:value={credLabel} />
			<input class="input" placeholder="Host (github.com)" bind:value={credHost} required />
			<input class="input" placeholder="Username (optional)" bind:value={credUsername} />
			<input class="input" type="password" autocomplete="off" placeholder="Token" bind:value={credToken} required />
			<button class="btn preset-filled-primary-500" type="submit">Add token</button>
		</form>
	</section>

	<section class="card preset-filled-surface-100-900 space-y-3 p-6">
		<div class="flex items-center justify-between">
			<h2 class="h5">Self-checks</h2>
			<button class="btn btn-sm preset-tonal" onclick={runChecks} disabled={checking}>
				{checking ? 'Running…' : 'Run checks'}
			</button>
		</div>
		{#if checks.length > 0}
			<ul class="space-y-2 text-sm">
				{#each checks as check (check.name)}
					<li class="flex items-start gap-2">
						<span class="badge {checkClass(check.status)}">{check.status}</span>
						<span><strong>{check.name}</strong><span class="block text-xs opacity-70">{check.detail}</span></span>
					</li>
				{/each}
			</ul>
		{/if}
		<details class="text-xs opacity-80">
			<summary class="cursor-pointer">Host prerequisites DevHangar cannot check from inside its container</summary>
			<ul class="mt-2 list-disc space-y-1 pl-5">
				<li><code>sshd</code> is running on the host (<code>systemctl enable --now sshd</code> on Arch).</li>
				<li>The <code>docker</code> CLI is on the SSH user's <code>PATH</code>.</li>
				<li>That user can reach the Docker socket.</li>
			</ul>
		</details>
	</section>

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
