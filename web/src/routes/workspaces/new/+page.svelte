<script lang="ts">
	import { goto } from '$app/navigation';
	import { api } from '$lib/api';

	let repoUrl = $state('');
	let branch = $state('');
	let name = $state('');
	let submitting = $state(false);
	let error = $state<string | null>(null);

	async function submit(event: SubmitEvent) {
		event.preventDefault();
		submitting = true;
		error = null;

		try {
			const created = await api.createWorkspace({
				repoUrl,
				branch: branch || undefined,
				name: name || undefined
			});

			await goto(`/workspaces/${created.workspace.slug}?operation=${created.operationId}`);
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not create the workspace';
			submitting = false;
		}
	}
</script>

<h1 class="h3 mb-6">New workspace</h1>

<form class="card preset-filled-surface-100-900 max-w-xl space-y-4 p-6" onsubmit={submit}>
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

	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}

	<button class="btn preset-filled-primary-500" type="submit" disabled={submitting}>
		{submitting ? 'Creating…' : 'Create'}
	</button>
</form>
