<script lang="ts">
	import CloudUpload from '@lucide/svelte/icons/cloud-upload';
	import Plus from '@lucide/svelte/icons/plus';
	import RefreshCw from '@lucide/svelte/icons/refresh-cw';
	import Save from '@lucide/svelte/icons/save';
	import Trash from '@lucide/svelte/icons/trash';
	import EnvVarEditor from '$lib/components/EnvVarEditor.svelte';
	import SshServerPanel from '$lib/components/SshServerPanel.svelte';
	import UpdatesPanel from '$lib/components/UpdatesPanel.svelte';
	import IconButton from '$lib/components/IconButton.svelte';
	import SshSetupWizard from '$lib/components/SshSetupWizard.svelte';
	import { api } from '$lib/api';
	import { copyText } from '$lib/clipboard';
	import type { Credential, DiskUsageEntry, SystemCheck, SystemStatus } from '$lib/types';

	let sshHostAlias = $state('');
	let wizardOpen = $state(false);
	let defaultGitName = $state('');
	let defaultGitEmail = $state('');
	let idleStopEnabled = $state(false);
	let idleStopMinutes = $state(60);
	let remoteUrl = $state('');
	let remoteCredentialId = $state('');
	let pushHours = $state(0);
	let disk = $state<DiskUsageEntry[]>([]);
	let diskMessage = $state<string | null>(null);
	let system = $state<SystemStatus | null>(null);
	let credentials = $state<Credential[]>([]);
	let checks = $state<SystemCheck[]>([]);
	let checking = $state(false);
	let credLabel = $state('');
	let credHost = $state('github.com');
	let credUsername = $state('');
	let credToken = $state('');
	let credKind = $state<'Token' | 'SshKey'>('Token');
	let credImport = $state(false);
	let credPrivateKey = $state('');
	let copiedKeyId = $state<string | null>(null);
	let message = $state<string | null>(null);
	let error = $state<string | null>(null);

	async function load() {
		const settings = await api.getSettings();
		sshHostAlias = settings.sshHostAlias ?? '';
		defaultGitName = settings.defaultGitName ?? '';
		defaultGitEmail = settings.defaultGitEmail ?? '';
		idleStopEnabled = settings.idleStopEnabled;
		idleStopMinutes = settings.idleStopMinutes;
		remoteUrl = settings.configStoreRemoteUrl ?? '';
		remoteCredentialId = settings.configStoreCredentialId ?? '';
		pushHours = settings.configStorePushIntervalHours;
		system = await api.getSystem();
		credentials = await api.listCredentials();
	}

	async function save(event: SubmitEvent) {
		event.preventDefault();
		message = null;
		error = null;

		try {
			await api.saveSettings({
				sshHostAlias: sshHostAlias || null,
				defaultGitName: defaultGitName || null,
				defaultGitEmail: defaultGitEmail || null,
				idleStopEnabled,
				idleStopMinutes,
				configStoreRemoteUrl: remoteUrl || null,
				configStoreCredentialId: remoteCredentialId || null,
				configStorePushIntervalHours: pushHours
			});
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
				kind: credKind,
				token: credKind === 'Token' ? credToken : undefined,
				privateKey: credKind === 'SshKey' && credImport ? credPrivateKey : undefined
			});
			credLabel = '';
			credUsername = '';
			credToken = '';
			credPrivateKey = '';
			credentials = await api.listCredentials();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not save the credential';
		}
	}

	async function copyPublicKey(credential: Credential) {
		if (!credential.publicKey) {
			return;
		}

		const copied = await copyText(credential.publicKey);

		if (!copied) {
			error = 'Could not copy automatically. Select the key and copy it yourself.';
			return;
		}

		copiedKeyId = credential.id;
		setTimeout(() => (copiedKeyId = null), 2000);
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

	async function pushNow() {
		message = null;
		error = null;

		try {
			await api.pushConfigStore();
			message = 'Pushed';
		} catch (e) {
			error = e instanceof Error ? e.message : 'Push failed';
		}
	}

	async function loadDisk() {
		try {
			disk = await api.getDiskUsage();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not read disk usage';
		}
	}

	async function prune(target: 'BuildCache' | 'DanglingImages') {
		diskMessage = null;

		try {
			const result = await api.prune(target);
			diskMessage = result.summary;
			await loadDisk();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Prune failed';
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

<SshSetupWizard bind:open={wizardOpen} onSaved={load} />

<div class="grid items-start gap-6 xl:grid-cols-2">
	<form class="card preset-filled-surface-100-900 space-y-6 p-6 xl:col-span-2" onsubmit={save}>
		<div class="grid gap-6 md:grid-cols-2 2xl:grid-cols-4">
		<label class="label">
			<span class="label-text">SSH host alias</span>
			<input class="input" bind:value={sshHostAlias} placeholder="macmini" />
			<span class="text-xs opacity-70">
				The name your computers use in ~/.ssh/config. Used to build the “Open in VS Code” link. Empty means the built-in SSH
				server (see Connect VS Code below).
			</span>
			<button type="button" class="btn btn-sm preset-tonal mt-1" onclick={() => (wizardOpen = true)}>SSH setup guide</button>
		</label>

		<fieldset class="space-y-2">
			<legend class="label-text">Default git identity (inside containers)</legend>
			<input class="input" bind:value={defaultGitName} placeholder="Name" />
			<input class="input" bind:value={defaultGitEmail} placeholder="Email" />
			<span class="text-xs opacity-70">Each workspace can override this in its Options.</span>
		</fieldset>

		<fieldset class="space-y-2">
			<legend class="label-text">Idle auto-stop</legend>
			<label class="flex items-center gap-2 text-sm">
				<input type="checkbox" class="checkbox" bind:checked={idleStopEnabled} />
				Stop workspaces with no activity
			</label>
			<input class="input" type="number" min="1" bind:value={idleStopMinutes} />
			<span class="text-xs opacity-70">Minutes with no running sessions and low CPU.</span>
		</fieldset>

		<fieldset class="space-y-2">
			<legend class="label-text">Config Store backup</legend>
			<input class="input" bind:value={remoteUrl} placeholder="Remote URL (empty = no backup)" />
			<select class="select" bind:value={remoteCredentialId}>
				<option value="">No credential (SSH)</option>
				{#each credentials as credential (credential.id)}
					<option value={credential.id}>{credential.label}</option>
				{/each}
			</select>
			<input class="input" type="number" min="0" bind:value={pushHours} />
			<span class="text-xs opacity-70">Push every N hours (0 = only when you press Push now).</span>
			<button type="button" class="btn btn-sm preset-tonal" onclick={pushNow}><CloudUpload class="size-4" />Push now</button>
		</fieldset>

		</div>

		{#if message}
			<p class="text-sm text-success-500">{message}</p>
		{/if}
		{#if error}
			<p class="text-sm text-error-500">{error}</p>
		{/if}

		<button class="btn preset-filled-primary-500" type="submit"><Save class="size-4" />Save</button>
	</form>

	<section class="card preset-filled-surface-100-900 space-y-3 p-6">
		<h2 class="h5">Environment variables</h2>
		<p class="text-xs opacity-70">
			Passed into every workspace container, for things like API tokens. A workspace can override any of them in its own
			Environment tab. Mark a value as secret to encrypt it and hide it; secrets are never shown again.
		</p>
		<EnvVarEditor />
	</section>

	<SshServerPanel />

	<UpdatesPanel />

	<section class="card preset-filled-surface-100-900 space-y-4 p-6">
		<h2 class="h5">Git credentials</h2>
		<p class="text-xs opacity-70">
			Tokens and private keys are encrypted at rest and never shown again. Pick one when creating a workspace. For an SSH
			key, add the public key below to your git host (on GitHub: Settings, SSH and GPG keys) before cloning.
		</p>

		{#if credentials.length > 0}
			<ul class="space-y-2 text-sm">
				{#each credentials as credential (credential.id)}
					<li class="space-y-1">
						<div class="flex items-center justify-between gap-2">
							<span>
								{credential.label}
								<span class="opacity-60">· {credential.kind === 'SshKey' ? 'SSH key' : 'token'} · {credential.host}{credential.username ? ` · ${credential.username}` : ''}</span>
							</span>
							<IconButton icon={Trash} label="Delete credential" small variant="preset-tonal-error" onclick={() => removeCredential(credential.id)} />
						</div>
						{#if credential.publicKey}
							<div class="flex items-center gap-2">
								<code class="block flex-1 truncate rounded bg-surface-200-800 px-2 py-1 text-xs" title={credential.publicKey}>{credential.publicKey}</code>
								<button type="button" class="btn btn-sm preset-tonal" onclick={() => copyPublicKey(credential)}>
									{copiedKeyId === credential.id ? 'Copied' : 'Copy'}
								</button>
							</div>
						{/if}
					</li>
				{/each}
			</ul>
		{/if}

		<form class="grid gap-2" onsubmit={addCredential}>
			<select class="select" bind:value={credKind}>
				<option value="Token">Access token (HTTPS)</option>
				<option value="SshKey">SSH key</option>
			</select>
			<input class="input" placeholder="Label" bind:value={credLabel} />
			<input class="input" placeholder="Host (github.com)" bind:value={credHost} required />
			{#if credKind === 'Token'}
				<input class="input" placeholder="Username (optional)" bind:value={credUsername} />
				<input class="input" type="password" autocomplete="off" placeholder="Token" bind:value={credToken} required />
			{:else}
				<label class="flex items-center gap-2 text-sm">
					<input type="checkbox" class="checkbox" bind:checked={credImport} />
					Import an existing private key instead of generating one
				</label>
				{#if credImport}
					<textarea
						class="textarea font-mono text-xs"
						rows="6"
						placeholder="-----BEGIN OPENSSH PRIVATE KEY-----"
						bind:value={credPrivateKey}
						required
					></textarea>
					<p class="text-xs opacity-70">The key must not have a passphrase.</p>
				{/if}
			{/if}
			<button class="btn preset-filled-primary-500" type="submit">
				<Plus class="size-4" />{credKind === 'Token' ? 'Add token' : credImport ? 'Import key' : 'Generate key'}
			</button>
		</form>
	</section>

	<section class="card preset-filled-surface-100-900 space-y-3 p-6">
		<div class="flex items-center justify-between">
			<h2 class="h5">Docker disk usage</h2>
			<IconButton icon={RefreshCw} label="Refresh" small onclick={loadDisk} />
		</div>
		{#if disk.length > 0}
			<table class="table text-sm">
				<thead><tr><th>Type</th><th>Count</th><th>Size</th><th>Reclaimable</th></tr></thead>
				<tbody>
					{#each disk as entry (entry.type)}
						<tr><td>{entry.type}</td><td>{entry.totalCount}</td><td>{entry.size}</td><td>{entry.reclaimable}</td></tr>
					{/each}
				</tbody>
			</table>
			<div class="flex gap-2">
				<button class="btn btn-sm preset-tonal-warning" onclick={() => prune('BuildCache')}>Prune build cache</button>
				<button class="btn btn-sm preset-tonal-warning" onclick={() => prune('DanglingImages')}>Prune dangling images</button>
			</div>
		{/if}
		{#if diskMessage}
			<p class="text-xs opacity-80">{diskMessage}</p>
		{/if}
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
