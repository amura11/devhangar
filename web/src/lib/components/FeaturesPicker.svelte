<script lang="ts">
	import Plus from '@lucide/svelte/icons/plus';
	import IconButton from '$lib/components/IconButton.svelte';
	import { api } from '$lib/api';
	import type { CatalogItem } from '$lib/types';
	import { applyEdits, modify, parse } from 'jsonc-parser';

	let { value = $bindable() }: { value: string } = $props();

	let open = $state(false);
	let features = $state<CatalogItem[]>([]);
	let filter = $state('');
	let error = $state<string | null>(null);

	const maxShown = 30;
	const shown = $derived(
		features
			.filter((f) => `${f.id} ${f.name}`.toLowerCase().includes(filter.toLowerCase()))
			.slice(0, maxShown)
	);

	async function toggle() {
		open = !open;

		if (open && features.length === 0) {
			try {
				features = await api.listFeatures();
			} catch (e) {
				error = e instanceof Error ? e.message : 'Could not load the features list';
			}
		}
	}

	function add(feature: CatalogItem) {
		const major = feature.version.split('.')[0];
		const key = `${feature.id}:${major}`;
		const current = parse(value) ?? {};

		if (current.features && key in current.features) {
			return;
		}

		const edits = modify(value, ['features', key], {}, { formattingOptions: { insertSpaces: false, tabSize: 1 } });
		value = applyEdits(value, edits);
	}
</script>

<div class="space-y-2">
	<button type="button" class="btn btn-sm preset-tonal" onclick={toggle}>
		{open ? 'Hide features' : 'Add features…'}
	</button>

	{#if open}
		<div class="card preset-filled-surface-100-900 space-y-2 p-3">
			<input class="input" placeholder="Search features" bind:value={filter} />
			{#if error}
				<p class="text-sm text-error-500">{error}</p>
			{/if}
			<ul class="max-h-64 space-y-1 overflow-y-auto text-sm">
				{#each shown as feature (feature.id)}
					<li class="flex items-start justify-between gap-2">
						<span>
							<strong>{feature.name}</strong>
							<span class="block text-xs opacity-70">{feature.description}</span>
						</span>
						<IconButton icon={Plus} label="Add feature" small onclick={() => add(feature)} />
					</li>
				{/each}
			</ul>
		</div>
	{/if}
</div>
