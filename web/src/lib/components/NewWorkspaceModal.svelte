<script lang="ts">
	import Plus from '@lucide/svelte/icons/plus';
	import { goto } from '$app/navigation';
	import Modal from './Modal.svelte';
	import { api } from '$lib/api';
	import { suggestCredential } from '$lib/repo-host';
	import type { Credential, HostKeyCheck, Template } from '$lib/types';

	let { open = $bindable(false) }: { open: boolean } = $props();

	let repoUrl = $state('');
	let branch = $state('');
	let name = $state('');
	let repoFolder = $state('');
	let templateId = $state('');
	let templates = $state<Template[]>([]);
	let credentialId = $state('');
	let credentials = $state<Credential[]>([]);
	let credentialChosenByUser = $state(false);
	let suggestedCredential = $derived(suggestCredential(credentials, repoUrl));
	let pendingHostKey = $state<HostKeyCheck | null>(null);
	let submitting = $state(false);
	let error = $state<string | null>(null);

	$effect(() => {
		if (!open) {
			return;
		}

		api.listTemplates().then((list) => (templates = list)).catch(() => {});
		api.listCredentials().then((list) => (credentials = list)).catch(() => {});
	});

	// Follow the repo URL with a credential for its host until the user picks one themselves.
	$effect(() => {
		if (credentialChosenByUser) {
			return;
		}

		credentialId = suggestedCredential?.id ?? '';
	});

	async function submit(event: SubmitEvent) {
		event.preventDefault();
		error = null;
		submitting = true;

		try {
			const hostKey = await api.checkHostKey(repoUrl);

			if (hostKey.usesSsh && !hostKey.isTrusted) {
				pendingHostKey = hostKey;
				submitting = false;
				return;
			}

			await create();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not create the workspace';
			submitting = false;
		}
	}

	async function trustAndCreate() {
		if (!pendingHostKey) {
			return;
		}

		submitting = true;
		error = null;

		try {
			const fingerprints = pendingHostKey.keys.map((key) => key.fingerprint);
			await api.trustHostKey(repoUrl, fingerprints);
			pendingHostKey = null;
			await create();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not trust the host';
			submitting = false;
		}
	}

	async function create() {
		const created = await api.createWorkspace({
			repoUrl,
			branch: branch || undefined,
			name: name || undefined,
			templateId: templateId || undefined,
			credentialId: credentialId || undefined,
			repoFolder: repoFolder || undefined
		});

		open = false;
		await goto(`/workspaces/${created.workspace.slug}?operation=${created.operationId}`);
	}
</script>

<Modal bind:open title="New workspace">
<form class="space-y-4" onsubmit={submit}>
	<label class="label">
		<span class="label-text">Repository URL</span>
		<input
			class="input"
			bind:value={repoUrl}
			required
			placeholder="git@github.com:owner/repo.git"
		/>
	</label>

	<label class="label">
		<span class="label-text">Branch (optional)</span>
		<input class="input" bind:value={branch} placeholder="default branch" />
	</label>

	<label class="label">
		<span class="label-text">Name (optional)</span>
		<input class="input" bind:value={name} placeholder="owner-repo" />
	</label>

	<label class="label">
		<span class="label-text">Repo folder name (optional)</span>
		<input class="input" bind:value={repoFolder} placeholder="repo name from the URL" />
		<span class="text-xs opacity-70">
			The folder the repo is cloned into, which is also its path in the container (/workspaces/&lt;folder&gt;).
		</span>
	</label>

	<label class="label">
		<span class="label-text">Devcontainer config</span>
		<select class="select" bind:value={templateId}>
			<option value="">Use the repo's own (detected after cloning)</option>
			{#each templates as template (template.id)}
				<option value={template.id}>Detached from template: {template.name}</option>
			{/each}
		</select>
		<span class="text-xs opacity-70">
			Picking a Template stores the config outside the repo, so the clone stays untouched.
		</span>
	</label>

	<label class="label">
		<span class="label-text">Git credential (token or SSH key)</span>
		<select class="select" bind:value={credentialId} onchange={() => (credentialChosenByUser = true)}>
			<option value="">None (host SSH agent or public repo)</option>
			{#each credentials as credential (credential.id)}
				<option value={credential.id}>{credential.label} ({credential.host})</option>
			{/each}
		</select>
		{#if !credentialChosenByUser && suggestedCredential}
			<span class="text-xs opacity-70">Chosen because it is saved for {suggestedCredential.host}.</span>
		{/if}
	</label>

	{#if pendingHostKey}
		<div class="card preset-tonal-warning space-y-2 p-4">
			<p class="text-sm">
				DevHangar has not connected to <strong>{pendingHostKey.host}</strong> before. Compare these fingerprints with
				the ones the host publishes, then trust it.
			</p>
			<ul class="space-y-1 font-mono text-xs break-all">
				{#each pendingHostKey.keys as key (key.fingerprint)}
					<li>{key.keyType}: {key.fingerprint}</li>
				{/each}
			</ul>
			<div class="flex gap-2">
				<button class="btn btn-sm preset-filled-warning-500" type="button" onclick={trustAndCreate}>
					Trust and create
				</button>
				<button class="btn btn-sm preset-tonal" type="button" onclick={() => (pendingHostKey = null)}>Cancel</button>
			</div>
		</div>
	{/if}

	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}

	<button class="btn preset-filled-primary-500" type="submit" disabled={submitting}>
		<Plus class="size-4" />
		{submitting ? 'Creating…' : 'Create'}
	</button>
</form>
</Modal>
