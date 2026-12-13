<script lang="ts">
	import Lock from '@lucide/svelte/icons/lock';
	import Upload from '@lucide/svelte/icons/upload';
	import { api } from '$lib/api';
	import EnvVarEditor from '$lib/components/EnvVarEditor.svelte';
	import type { EffectiveEnvVar, EnvVarSource } from '$lib/types';

	let { slug, running }: { slug: string; running: boolean } = $props();

	const masked = '••••••••';
	const sourceLabels: Record<EnvVarSource, string> = {
		Global: 'Global',
		Workspace: 'This workspace',
		OverridesGlobal: 'Overrides global'
	};

	let effective = $state<EffectiveEnvVar[]>([]);
	let message = $state<string | null>(null);
	let error = $state<string | null>(null);

	async function loadEffective() {
		effective = await api.getEffectiveEnv(slug);
	}

	async function apply() {
		message = null;
		error = null;

		try {
			await api.applyEnv(slug);
			message = 'Written into the running container. Open a new terminal, or reconnect VS Code, to pick it up.';
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not apply';
		}
	}

	$effect(() => {
		loadEffective().catch((e) => (error = e instanceof Error ? e.message : 'Could not load variables'));
	});
</script>

<div class="grid gap-6 lg:grid-cols-2">
	<section class="card preset-filled-surface-100-900 space-y-3 p-4">
		<h2 class="h5">This workspace's variables</h2>
		<p class="text-xs opacity-70">
			These apply only here and replace a global variable with the same name. Global variables are managed in Settings.
		</p>
		<EnvVarEditor {slug} onChanged={loadEffective} />
	</section>

	<section class="card preset-filled-surface-100-900 space-y-3 p-4">
		<div class="flex items-center justify-between gap-2">
			<h2 class="h5">What the container gets</h2>
			<button class="btn btn-sm preset-tonal" onclick={apply} disabled={!running} title={running ? '' : 'Start the workspace first'}>
				<Upload class="size-4" />Apply now
			</button>
		</div>

		{#if effective.length === 0}
			<p class="text-sm opacity-70">No variables.</p>
		{:else}
			<ul class="divide-y divide-surface-300-700 text-sm">
				{#each effective as variable (variable.name)}
					<li class="flex items-center justify-between gap-2 py-2">
						<div class="min-w-0">
							<span class="font-mono">{variable.name}</span>
							<span class="block truncate font-mono text-xs opacity-70">
								{#if variable.isSecret}<Lock class="mr-1 inline size-3" />{masked}{:else}{variable.value}{/if}
							</span>
						</div>
						<span class="badge shrink-0 {variable.source === 'OverridesGlobal' ? 'preset-filled-warning-500' : 'preset-tonal'}">
							{sourceLabels[variable.source]}
						</span>
					</li>
				{/each}
			</ul>
		{/if}

		<p class="text-xs opacity-70">
			Applied automatically whenever the workspace starts. The values are written to a private file inside the container, which
			login shells (VS Code, SSH, the terminal here) read. Anything already running keeps the old values until restarted.
		</p>

		{#if message}
			<p class="text-sm text-success-500">{message}</p>
		{/if}
		{#if error}
			<p class="text-sm text-error-500">{error}</p>
		{/if}
	</section>
</div>
