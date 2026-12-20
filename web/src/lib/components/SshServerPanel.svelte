<script lang="ts">
	import KeyRound from '@lucide/svelte/icons/key-round';
	import Plus from '@lucide/svelte/icons/plus';
	import Trash from '@lucide/svelte/icons/trash';
	import { api } from '$lib/api';
	import IconButton from '$lib/components/IconButton.svelte';
	import Modal from '$lib/components/Modal.svelte';
	import SshSetupWizard from '$lib/components/SshSetupWizard.svelte';
	import type { AuthorizedKey, SshServerInfo } from '$lib/types';

	let { onSettingsChanged }: { onSettingsChanged?: () => void } = $props();

	let info = $state<SshServerInfo | null>(null);
	let wizardOpen = $state(false);
	let wizardKeyId = $state<string | null>(null);
	let addOpen = $state(false);
	let newLabel = $state('');
	let newPublicKey = $state('');
	let addError = $state<string | null>(null);
	let error = $state<string | null>(null);

	async function refresh() {
		info = await api.getSshInfo();
	}

	function openWizard(keyId: string | null) {
		wizardKeyId = keyId;
		wizardOpen = true;
	}

	function openAdd() {
		newLabel = '';
		newPublicKey = '';
		addError = null;
		addOpen = true;
	}

	async function addKey(event: SubmitEvent) {
		event.preventDefault();
		addError = null;

		try {
			await api.addSshKey(newLabel.trim(), newPublicKey.trim());
			addOpen = false;
			await refresh();
		} catch (e) {
			addError = e instanceof Error ? e.message : 'Could not add the key';
		}
	}

	async function removeKey(key: AuthorizedKey) {
		if (!confirm(`Remove ${key.label || 'this key'}? That computer can no longer connect.`)) {
			return;
		}

		error = null;

		try {
			await api.removeSshKey(key.id);
			await refresh();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not remove the key';
		}
	}

	$effect(() => {
		refresh().catch((e) => (error = e instanceof Error ? e.message : 'Could not load the SSH server'));
	});
</script>

<section class="card preset-filled-surface-100-900 space-y-4 p-6">
	<div class="flex items-center justify-between gap-2">
		<h2 class="h5">Connect VS Code</h2>
		<div class="flex gap-2">
			<button type="button" class="btn btn-sm preset-tonal" onclick={() => openWizard(null)}>
				<KeyRound class="size-4" />Setup wizard
			</button>
			{#if info?.enabled}
				<button type="button" class="btn btn-sm preset-tonal" onclick={openAdd}><Plus class="size-4" />Add key</button>
			{/if}
		</div>
	</div>

	{#if info && !info.enabled}
		<p class="text-sm opacity-80">
			The built-in SSH server is turned off (<code>DEVHANGAR_SSH_PORT=0</code>). VS Code then connects through the host's own
			SSH: set the SSH host alias above to the name in your <code>~/.ssh/config</code>.
		</p>
	{:else if info}
		<p class="text-xs opacity-70">
			Computers allowed to connect to DevHangar's built-in SSH server.
			{#if info.running}
				<span class="text-success-500">Running</span> on port {info.port}.
			{:else}
				<span class="text-warning-500">Not running.</span>
				{info.error ?? 'It is still starting.'}
			{/if}
			{#if info.hostKeyFingerprint}
				<span class="block">Host key: {info.hostKeyFingerprint}</span>
			{/if}
		</p>

		{#if info.keys.length > 0}
			<ul class="divide-y divide-surface-300-700 text-sm">
				{#each info.keys as key (key.id)}
					<li class="flex items-center justify-between gap-2 py-2">
						<div class="min-w-0">
							{key.label || 'unnamed key'}
							<span class="block truncate text-xs opacity-60">{key.type} · {key.fingerprint}</span>
						</div>
						<div class="flex shrink-0 gap-1">
							<button type="button" class="btn btn-sm preset-tonal" onclick={() => openWizard(key.id)}>Set up</button>
							<IconButton icon={Trash} label="Remove key" small variant="preset-tonal-error" onclick={() => removeKey(key)} />
						</div>
					</li>
				{/each}
			</ul>
		{:else}
			<p class="text-sm opacity-70">No computer is allowed yet. Use the setup wizard to add one.</p>
		{/if}
	{/if}

	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}
</section>

<SshSetupWizard bind:open={wizardOpen} presetKeyId={wizardKeyId} onSaved={onSettingsChanged} onKeysChanged={refresh} />

<Modal bind:open={addOpen} title="Add a key">
	<form class="space-y-4" onsubmit={addKey}>
		<label class="label">
			<span class="label-text">Name</span>
			<input class="input" placeholder="Work laptop" bind:value={newLabel} />
		</label>
		<label class="label">
			<span class="label-text">Public key</span>
			<textarea
				class="textarea font-mono text-xs"
				rows="4"
				placeholder="The line from ~/.ssh/id_ed25519.pub"
				bind:value={newPublicKey}
				required
			></textarea>
			<span class="text-xs opacity-70">No key on that computer yet, or unsure how to set it up? Use the setup wizard instead.</span>
		</label>

		{#if addError}
			<p class="text-sm text-error-500">{addError}</p>
		{/if}

		<button class="btn preset-filled-primary-500" type="submit"><Plus class="size-4" />Add key</button>
	</form>
</Modal>
