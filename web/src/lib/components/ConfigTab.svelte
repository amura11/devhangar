<script lang="ts">
	import { api } from '$lib/api';
	import { starterConfig } from '$lib/config-schema';
	import FeaturesPicker from './FeaturesPicker.svelte';
	import ConfigEditor from '$lib/components/ConfigEditor.svelte';
	import HistoryPanel from '$lib/components/HistoryPanel.svelte';
	import type { Template, Workspace, WorkspaceConfig } from '$lib/types';

	let {
		workspace,
		onChanged,
		onStartRequested
	}: {
		workspace: Workspace;
		onChanged: () => Promise<void>;
		onStartRequested: () => Promise<void>;
	} = $props();

	let config = $state<WorkspaceConfig | null>(null);
	let templates = $state<Template[]>([]);
	let editorText = $state('');
	let selectedTemplateId = $state('');
	let message = $state<string | null>(null);
	let error = $state<string | null>(null);
	let historyKey = $state(0);

	const isDetached = $derived(workspace.configSource === 'Detached');
	const needsConfig = $derived(workspace.status === 'NeedsConfig');
	const hasDrift = $derived(isDetached && workspace.repoHasConfig);
	const isDirty = $derived(config !== null && editorText !== (config.detachedContent ?? ''));

	async function load() {
		config = await api.getWorkspaceConfig(workspace.slug);
		templates = await api.listTemplates();
		editorText = config.detachedContent ?? '';
	}

	async function run(action: () => Promise<void>, success: string) {
		message = null;
		error = null;

		try {
			await action();
			message = success;
			await onChanged();
			await load();
			historyKey++;
		} catch (e) {
			error = e instanceof Error ? e.message : 'Something went wrong';
		}
	}

	function switchToRepo() {
		return run(() => api.setConfigSource(workspace.slug, { source: 'Repo' }), 'Now using the repo config. Rebuild to apply.');
	}

	function forkRepoConfig() {
		return run(
			() => api.setConfigSource(workspace.slug, { source: 'Detached', copyFromRepo: true }),
			'Copied the repo config into a Detached Config. Rebuild to apply.'
		);
	}

	function useTemplate() {
		if (!selectedTemplateId) {
			return Promise.resolve();
		}

		return run(
			() => api.setConfigSource(workspace.slug, { source: 'Detached', templateId: selectedTemplateId }),
			'Created a Detached Config from the template.'
		);
	}

	function startFromScratch() {
		return run(
			() => api.setConfigSource(workspace.slug, { source: 'Detached', content: starterConfig }),
			'Created a starter Detached Config. Edit it, save, then start.'
		);
	}

	function reuseDetached() {
		return run(() => api.setConfigSource(workspace.slug, { source: 'Detached' }), 'Now using the Detached Config. Rebuild to apply.');
	}

	function save() {
		return run(() => api.saveWorkspaceConfig(workspace.slug, editorText), 'Saved. Rebuild to apply the change.');
	}

	function toggleMaterialize(event: Event) {
		const checked = (event.currentTarget as HTMLInputElement).checked;

		return run(() => api.setMaterialize(workspace.slug, checked), 'Saved. Rebuild to apply.');
	}

	async function saveAsTemplate() {
		const name = prompt('Template name');

		if (!name) {
			return;
		}

		await run(async () => {
			await api.createTemplate({ name, fromWorkspace: workspace.slug });
		}, `Saved as template “${name}”.`);
	}

	async function startNow() {
		await onStartRequested();
	}

	$effect(() => {
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not load the config'));
	});
</script>

<div class="space-y-6">
	{#if message}
		<p class="card preset-tonal-success p-3 text-sm">{message}</p>
	{/if}
	{#if error}
		<p class="card preset-tonal-error p-3 text-sm">{error}</p>
	{/if}

	{#if hasDrift}
		<div class="card preset-tonal-warning space-y-2 p-4">
			<p class="text-sm">Repo now has its own devcontainer config. Switch to it?</p>
			<button class="btn btn-sm preset-filled-warning-500" onclick={switchToRepo}>Use the repo config</button>
		</div>
	{/if}

	{#if needsConfig}
		<div class="card preset-tonal-tertiary space-y-3 p-4">
			<h2 class="h5">This repo has no devcontainer config</h2>
			<p class="text-sm">
				DevHangar can store one outside the repo, so the repo's git state stays clean.
			</p>

			<div class="flex flex-wrap items-end gap-2">
				<label class="label">
					<span class="label-text">Start from a Template</span>
					<select class="select" bind:value={selectedTemplateId}>
						<option value="">Choose…</option>
						{#each templates as template (template.id)}
							<option value={template.id}>{template.name}</option>
						{/each}
					</select>
				</label>
				<button class="btn preset-filled-primary-500" disabled={!selectedTemplateId} onclick={useTemplate}>
					Use template
				</button>
				<button class="btn preset-tonal" onclick={startFromScratch}>Start from scratch</button>
			</div>

			{#if isDetached}
				<button class="btn preset-filled-success-500" onclick={startNow}>Start the workspace</button>
			{/if}
		</div>
	{/if}

	{#if config}
		<section class="card preset-filled-surface-100-900 space-y-3 p-4">
			<div class="flex flex-wrap items-center justify-between gap-2">
				<h2 class="h5">Config source</h2>
				<span class="badge preset-tonal">{isDetached ? 'Detached Config' : 'Repo Config'}</span>
			</div>

			<div class="flex flex-wrap gap-2">
				{#if isDetached}
					<button class="btn btn-sm preset-tonal" disabled={!workspace.repoHasConfig} onclick={switchToRepo}>
						Use the repo's config
					</button>
				{:else}
					<button class="btn btn-sm preset-tonal" onclick={forkRepoConfig}>Copy repo config to Detached</button>
					<button class="btn btn-sm preset-tonal" onclick={reuseDetached} disabled={config.detachedContent === null}>
						Use the saved Detached Config
					</button>
				{/if}
			</div>

			{#if !isDetached}
				<div class="flex flex-wrap items-end gap-2">
					<label class="label">
						<span class="label-text">Or start from a Template</span>
						<select class="select" bind:value={selectedTemplateId}>
							<option value="">Choose…</option>
							{#each templates as template (template.id)}
								<option value={template.id}>{template.name}</option>
							{/each}
						</select>
					</label>
					<button class="btn btn-sm preset-tonal" disabled={!selectedTemplateId} onclick={useTemplate}>
						Replace with template
					</button>
				</div>
			{/if}
		</section>

		{#if isDetached}
			<section class="card preset-filled-surface-100-900 space-y-3 p-4">
				<h2 class="h5">devcontainer.json</h2>
				<FeaturesPicker bind:value={editorText} />
				<ConfigEditor bind:value={editorText} />

				<div class="flex flex-wrap items-center gap-2">
					<button class="btn preset-filled-primary-500" disabled={!isDirty} onclick={save}>Save</button>
					<button class="btn preset-tonal" onclick={saveAsTemplate}>Save as Template</button>
				</div>

				<label class="flex items-start gap-2 text-sm">
					<input class="checkbox mt-1" type="checkbox" checked={config.materializeDetached} onchange={toggleMaterialize} />
					<span>
						Materialize into the repo
						<span class="block text-xs opacity-70">
							Copies the config to <code>.devcontainer/</code> and hides it with a local-only git exclude, so VS Code's
							“Rebuild Container” works. <code>git clean -fdx</code> will delete it, and it conflicts if the repo later adds its own.
						</span>
					</span>
				</label>
			</section>

			<section class="card preset-filled-surface-100-900 p-4">
				<HistoryPanel
					loadHistory={() => api.getWorkspaceConfigHistory(workspace.slug)}
					loadVersion={(sha) => api.getWorkspaceConfigVersion(workspace.slug, sha)}
					restore={(sha) => api.restoreWorkspaceConfig(workspace.slug, sha)}
					onRestored={load}
					refreshKey={historyKey}
				/>
			</section>
		{:else if config.repoContent}
			<section class="card preset-filled-surface-100-900 space-y-3 p-4">
				<h2 class="h5">Repo's devcontainer.json (read-only)</h2>
				<ConfigEditor value={config.repoContent} readonly />
			</section>
		{/if}
	{/if}
</div>
