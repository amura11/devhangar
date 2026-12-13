<script lang="ts">
	import Save from '@lucide/svelte/icons/save';
	import { untrack } from 'svelte';
	import { api } from '$lib/api';
	import type { Workspace } from '$lib/types';

	let { workspace, onChanged }: { workspace: Workspace; onChanged: () => Promise<void> } = $props();

	const initial = untrack(() => workspace);

	let autoStart = $state(initial.autoStart);
	let idleText = $state(initial.idleStopMinutes === null ? '' : String(initial.idleStopMinutes));
	let gitName = $state(initial.gitUserName ?? '');
	let gitEmail = $state(initial.gitUserEmail ?? '');
	let message = $state<string | null>(null);
	let error = $state<string | null>(null);

	function parseIdle(): number | null {
		const trimmed = idleText.trim();

		return trimmed === '' ? null : Number(trimmed);
	}

	async function save(event: SubmitEvent) {
		event.preventDefault();
		message = null;
		error = null;

		try {
			await api.updateWorkspaceOptions(workspace.slug, {
				displayName: null,
				autoStart,
				idleStopMinutes: parseIdle(),
				gitUserName: gitName.trim() === '' ? null : gitName.trim(),
				gitUserEmail: gitEmail.trim() === '' ? null : gitEmail.trim()
			});
			message = 'Saved. Git identity is applied the next time the container starts.';
			await onChanged();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not save';
		}
	}
</script>

<form class="card preset-filled-surface-100-900 space-y-3 p-4" onsubmit={save}>
	<h2 class="h5">Options</h2>
	<label class="flex items-center gap-2 text-sm">
		<input type="checkbox" class="checkbox" bind:checked={autoStart} />
		Start automatically when DevHangar boots
	</label>
	<label class="label">
		<span class="label-text">Idle auto-stop (minutes)</span>
		<input class="input" bind:value={idleText} placeholder="inherit global setting · 0 = never" />
	</label>
	<label class="label">
		<span class="label-text">Git name</span>
		<input class="input" bind:value={gitName} placeholder="inherit global default" />
	</label>
	<label class="label">
		<span class="label-text">Git email</span>
		<input class="input" bind:value={gitEmail} placeholder="inherit global default" />
	</label>
	{#if message}
		<p class="text-sm text-success-500">{message}</p>
	{/if}
	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}
	<button class="btn preset-filled-primary-500" type="submit"><Save class="size-4" />Save options</button>
</form>
