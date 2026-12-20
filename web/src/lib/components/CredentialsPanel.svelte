<script lang="ts">
	import Plus from '@lucide/svelte/icons/plus';
	import Trash from '@lucide/svelte/icons/trash';
	import { api } from '$lib/api';
	import { copyText } from '$lib/clipboard';
	import IconButton from '$lib/components/IconButton.svelte';
	import Modal from '$lib/components/Modal.svelte';
	import type { Credential } from '$lib/types';

	let { onChanged }: { onChanged?: () => void } = $props();

	let credentials = $state<Credential[]>([]);
	let addOpen = $state(false);
	let label = $state('');
	let host = $state('github.com');
	let username = $state('');
	let token = $state('');
	let kind = $state<'Token' | 'SshKey'>('Token');
	let importKey = $state(false);
	let privateKey = $state('');
	let copiedKeyId = $state<string | null>(null);
	let addError = $state<string | null>(null);
	let error = $state<string | null>(null);

	const submitLabel = $derived(describeSubmit());

	async function load() {
		credentials = await api.listCredentials();
	}

	function describeSubmit(): string {
		if (kind === 'Token') {
			return 'Add token';
		}

		return importKey ? 'Import key' : 'Generate key';
	}

	function describeCredential(credential: Credential): string {
		const kindText = credential.kind === 'SshKey' ? 'SSH key' : 'token';
		const parts = [kindText, credential.host];

		if (credential.username) {
			parts.push(credential.username);
		}

		return parts.join(' · ');
	}

	function openAdd() {
		label = '';
		host = 'github.com';
		username = '';
		token = '';
		kind = 'Token';
		importKey = false;
		privateKey = '';
		addError = null;
		addOpen = true;
	}

	async function add(event: SubmitEvent) {
		event.preventDefault();
		addError = null;

		try {
			await api.createCredential({
				label,
				host,
				username: username || undefined,
				kind,
				token: kind === 'Token' ? token : undefined,
				privateKey: kind === 'SshKey' && importKey ? privateKey : undefined
			});
			addOpen = false;
			await load();
			onChanged?.();
		} catch (e) {
			addError = e instanceof Error ? e.message : 'Could not save the credential';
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

	async function remove(credential: Credential) {
		if (!confirm(`Delete the credential ${credential.label}?`)) {
			return;
		}

		error = null;

		try {
			await api.deleteCredential(credential.id);
			await load();
			onChanged?.();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not delete the credential';
		}
	}

	$effect(() => {
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not load the credentials'));
	});
</script>

<section class="card preset-filled-surface-100-900 space-y-4 p-6">
	<div class="flex items-center justify-between gap-2">
		<h2 class="h5">Git credentials</h2>
		<button type="button" class="btn btn-sm preset-tonal" onclick={openAdd}><Plus class="size-4" />Add</button>
	</div>
	<p class="text-xs opacity-70">
		Tokens and private keys are encrypted at rest and never shown again. Pick one when creating a workspace. For an SSH key,
		add its public key to your git host (on GitHub: Settings, SSH and GPG keys) before cloning.
	</p>

	{#if credentials.length === 0}
		<p class="text-sm opacity-70">None yet.</p>
	{:else}
		<ul class="divide-y divide-surface-300-700 text-sm">
			{#each credentials as credential (credential.id)}
				<li class="space-y-1 py-2">
					<div class="flex items-center justify-between gap-2">
						<div class="min-w-0">
							{credential.label}
							<span class="block truncate text-xs opacity-60">{describeCredential(credential)}</span>
						</div>
						<IconButton icon={Trash} label="Delete credential" small variant="preset-tonal-error" onclick={() => remove(credential)} />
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

	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}
</section>

<Modal bind:open={addOpen} title="Add a git credential">
	<form class="space-y-4" onsubmit={add}>
		<label class="label">
			<span class="label-text">Type</span>
			<select class="select" bind:value={kind}>
				<option value="Token">Access token (HTTPS)</option>
				<option value="SshKey">SSH key</option>
			</select>
		</label>

		<div class="grid gap-4 sm:grid-cols-2">
			<label class="label">
				<span class="label-text">Label</span>
				<input class="input" placeholder="Personal GitHub" bind:value={label} />
			</label>
			<label class="label">
				<span class="label-text">Host</span>
				<input class="input" placeholder="github.com" bind:value={host} required />
			</label>
		</div>

		{#if kind === 'Token'}
			<div class="grid gap-4 sm:grid-cols-2">
				<label class="label">
					<span class="label-text">Username (optional)</span>
					<input class="input" bind:value={username} />
				</label>
				<label class="label">
					<span class="label-text">Token</span>
					<input class="input" type="password" autocomplete="off" bind:value={token} required />
				</label>
			</div>
		{:else}
			<label class="flex items-center gap-2 text-sm">
				<input type="checkbox" class="checkbox" bind:checked={importKey} />
				Import an existing private key instead of generating one
			</label>
			{#if importKey}
				<label class="label">
					<span class="label-text">Private key</span>
					<textarea class="textarea font-mono text-xs" rows="6" placeholder="-----BEGIN OPENSSH PRIVATE KEY-----" bind:value={privateKey} required
					></textarea>
					<span class="text-xs opacity-70">The key must not have a passphrase.</span>
				</label>
			{:else}
				<p class="text-xs opacity-70">DevHangar generates a key pair. Copy the public key from the list afterwards and add it to your git host.</p>
			{/if}
		{/if}

		{#if addError}
			<p class="text-sm text-error-500">{addError}</p>
		{/if}

		<button class="btn preset-filled-primary-500" type="submit"><Plus class="size-4" />{submitLabel}</button>
	</form>
</Modal>
