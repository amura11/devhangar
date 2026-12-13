<script lang="ts">
	import Save from '@lucide/svelte/icons/save';
	import Trash from '@lucide/svelte/icons/trash';
	import { goto } from '$app/navigation';
	import { page } from '$app/state';
	import { api } from '$lib/api';
	import IconButton from '$lib/components/IconButton.svelte';
	import ConfigEditor from '$lib/components/ConfigEditor.svelte';
	import FeaturesPicker from '$lib/components/FeaturesPicker.svelte';
	import HistoryPanel from '$lib/components/HistoryPanel.svelte';
	import type { Template } from '$lib/types';

	const id = $derived(page.params.id ?? '');

	let template = $state<Template | null>(null);
	let name = $state('');
	let description = $state('');
	let content = $state('');
	let message = $state<string | null>(null);
	let error = $state<string | null>(null);
	let historyKey = $state(0);

	async function load() {
		template = await api.getTemplate(id);
		name = template.name;
		description = template.description;
		content = template.content ?? '';
	}

	async function save(event: SubmitEvent) {
		event.preventDefault();
		message = null;
		error = null;

		try {
			await api.updateTemplate(id, { name, description, content });
			message = 'Saved';
			historyKey++;
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not save';
		}
	}

	async function remove() {
		if (!confirm('Delete this template? Its history stays recoverable in the Config Store.')) {
			return;
		}

		await api.deleteTemplate(id);
		await goto('/templates');
	}

	$effect(() => {
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not load the template'));
	});
</script>

{#if template}
	<h1 class="h3 mb-6">{template.name}</h1>

	<div class="grid gap-6 lg:grid-cols-[2fr_1fr]">
		<form class="card preset-filled-surface-100-900 space-y-4 p-6" onsubmit={save}>
			<label class="label">
				<span class="label-text">Name</span>
				<input class="input" bind:value={name} required />
			</label>
			<label class="label">
				<span class="label-text">Description</span>
				<input class="input" bind:value={description} />
			</label>

			<FeaturesPicker bind:value={content} />
			<ConfigEditor bind:value={content} />

			{#if message}
				<p class="text-sm text-success-500">{message}</p>
			{/if}
			{#if error}
				<p class="text-sm text-error-500">{error}</p>
			{/if}

			<div class="flex gap-2">
				<button class="btn preset-filled-primary-500" type="submit"><Save class="size-4" />Save</button>
				<IconButton icon={Trash} label="Delete template" variant="preset-tonal-error" onclick={remove} />
			</div>
		</form>

		<div class="card preset-filled-surface-100-900 p-4">
			<HistoryPanel
				loadHistory={() => api.getTemplateHistory(id)}
				loadVersion={(sha) => api.getTemplateVersion(id, sha)}
				restore={(sha) => api.restoreTemplate(id, sha)}
				onRestored={load}
				refreshKey={historyKey}
			/>
		</div>
	</div>
{:else if error}
	<p class="card preset-filled-error-500 p-4">{error}</p>
{:else}
	<p class="opacity-70">Loading…</p>
{/if}
