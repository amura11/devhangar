<script lang="ts">
	import { goto } from '$app/navigation';
	import { api } from '$lib/api';
	import ConfigEditor from '$lib/components/ConfigEditor.svelte';
	import { starterConfig } from '$lib/config-schema';
	import type { CatalogItem, Template } from '$lib/types';

	let templates = $state<Template[]>([]);
	let creating = $state(false);
	let name = $state('');
	let description = $state('');
	let content = $state(starterConfig);
	let error = $state<string | null>(null);
	let official = $state<CatalogItem[]>([]);
	let showOfficial = $state(false);
	let officialFilter = $state('');
	const officialShown = $derived(
		official.filter((t) => `${t.id} ${t.name}`.toLowerCase().includes(officialFilter.toLowerCase())).slice(0, 40)
	);

	async function load() {
		templates = await api.listTemplates();
	}

	async function toggleOfficial() {
		showOfficial = !showOfficial;

		if (showOfficial && official.length === 0) {
			try {
				official = await api.listOfficialTemplates();
			} catch (e) {
				error = e instanceof Error ? e.message : 'Could not load the official templates';
			}
		}
	}

	async function importOfficial(item: CatalogItem) {
		error = null;

		try {
			const created = await api.importOfficialTemplate(item.id, null);
			await goto(`/templates/${created.id}`);
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not import the template';
		}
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
	<div class="flex gap-2">
		<button class="btn preset-tonal" onclick={toggleOfficial}>
			{showOfficial ? 'Hide official' : 'Import official…'}
		</button>
		<button class="btn preset-filled-primary-500" onclick={() => (creating = !creating)}>
			{creating ? 'Cancel' : 'New template'}
		</button>
	</div>
</div>

{#if error}
	<p class="mb-4 text-sm text-error-500">{error}</p>
{/if}

{#if showOfficial}
	<section class="card preset-filled-surface-100-900 mb-6 space-y-2 p-4">
		<input class="input" placeholder="Search official templates" bind:value={officialFilter} />
		<ul class="max-h-72 space-y-1 overflow-y-auto text-sm">
			{#each officialShown as item (item.id)}
				<li class="flex items-start justify-between gap-2">
					<span><strong>{item.name}</strong><span class="block text-xs opacity-70">{item.description}</span></span>
					<button class="btn btn-sm preset-tonal" onclick={() => importOfficial(item)}>Import</button>
				</li>
			{/each}
		</ul>
	</section>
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
