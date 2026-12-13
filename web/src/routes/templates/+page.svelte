<script lang="ts">
	import { goto } from '$app/navigation';
	import { api } from '$lib/api';
	import ConfigEditor from '$lib/components/ConfigEditor.svelte';
	import { starterConfig } from '$lib/config-schema';
	import type { Template } from '$lib/types';

	let templates = $state<Template[]>([]);
	let creating = $state(false);
	let name = $state('');
	let description = $state('');
	let content = $state(starterConfig);
	let error = $state<string | null>(null);

	async function load() {
		templates = await api.listTemplates();
	}

	async function create(event: SubmitEvent) {
		event.preventDefault();
		error = null;

		try {
			const created = await api.createTemplate({ name, description, content });
			await goto(`/templates/${created.id}`);
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not create the template';
		}
	}

	$effect(() => {
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not load templates'));
	});
</script>

<div class="mb-6 flex items-center justify-between">
	<h1 class="h3">Templates</h1>
	<button class="btn preset-filled-primary-500" onclick={() => (creating = !creating)}>
		{creating ? 'Cancel' : 'New template'}
	</button>
</div>

{#if error}
	<p class="mb-4 text-sm text-error-500">{error}</p>
{/if}

{#if creating}
	<form class="card preset-filled-surface-100-900 mb-6 space-y-4 p-6" onsubmit={create}>
		<label class="label">
			<span class="label-text">Name</span>
			<input class="input" bind:value={name} required placeholder="Node 22 + pnpm" />
		</label>
		<label class="label">
			<span class="label-text">Description</span>
			<input class="input" bind:value={description} />
		</label>
		<ConfigEditor bind:value={content} />
		<button class="btn preset-filled-primary-500" type="submit">Create</button>
	</form>
{/if}

{#if templates.length === 0}
	<p class="opacity-70">No templates yet. Save a workspace's Detached Config as a Template, or create one here.</p>
{:else}
	<ul class="grid gap-4 sm:grid-cols-2">
		{#each templates as template (template.id)}
			<li>
				<a href="/templates/{template.id}" class="card preset-filled-surface-100-900 block space-y-1 p-4 hover:preset-filled-surface-200-800">
					<span class="h5">{template.name}</span>
					{#if template.description}
						<p class="text-sm opacity-70">{template.description}</p>
					{/if}
				</a>
			</li>
		{/each}
	</ul>
{/if}
