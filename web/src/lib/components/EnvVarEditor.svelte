<script lang="ts">
	import Lock from '@lucide/svelte/icons/lock';
	import Pencil from '@lucide/svelte/icons/pencil';
	import Plus from '@lucide/svelte/icons/plus';
	import Trash from '@lucide/svelte/icons/trash';
	import { api } from '$lib/api';
	import IconButton from '$lib/components/IconButton.svelte';
	import Modal from '$lib/components/Modal.svelte';
	import type { EnvVar } from '$lib/types';

	let { slug, onChanged }: { slug?: string; onChanged?: () => void } = $props();

	const masked = '••••••••';

	let variables = $state<EnvVar[]>([]);
	let newName = $state('');
	let newValue = $state('');
	let newSecret = $state(false);
	let editing = $state<EnvVar | null>(null);
	let editOpen = $state(false);
	let editValue = $state('');
	let editSecret = $state(false);
	let error = $state<string | null>(null);

	async function load() {
		variables = await api.listEnv(slug);
	}

	async function add(event: SubmitEvent) {
		event.preventDefault();
		error = null;

		try {
			await api.createEnv({ name: newName.trim(), value: newValue, isSecret: newSecret }, slug);
			newName = '';
			newValue = '';
			newSecret = false;
			await load();
			onChanged?.();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not add the variable';
		}
	}

	function startEdit(variable: EnvVar) {
		editing = variable;
		editValue = variable.value ?? '';
		editSecret = variable.isSecret;
		editOpen = true;
	}

	/** An empty box on a secret means "keep it", since the current value is never shown. */
	async function saveEdit(event: SubmitEvent) {
		event.preventDefault();

		if (!editing) {
			return;
		}

		const keep = editing.isSecret && editValue === '';

		try {
			await api.updateEnv(editing.id, { value: keep ? null : editValue, isSecret: editSecret });
			editOpen = false;
			await load();
			onChanged?.();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not save the variable';
			editOpen = false;
		}
	}

	async function remove(variable: EnvVar) {
		if (!confirm(`Delete ${variable.name}?`)) {
			return;
		}

		try {
			await api.deleteEnv(variable.id);
			await load();
			onChanged?.();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not delete the variable';
		}
	}

	$effect(() => {
		void slug;
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not load variables'));
	});
</script>

<div class="space-y-3">
	{#if variables.length === 0}
		<p class="text-sm opacity-70">None yet.</p>
	{:else}
		<ul class="divide-y divide-surface-300-700 text-sm">
			{#each variables as variable (variable.id)}
				<li class="flex items-center justify-between gap-2 py-2">
					<div class="min-w-0">
						<span class="font-mono">{variable.name}</span>
						<span class="block truncate font-mono text-xs opacity-70">
							{#if variable.isSecret}
								<Lock class="mr-1 inline size-3" />{masked}
							{:else}
								{variable.value}
							{/if}
						</span>
					</div>
					<div class="flex shrink-0 gap-1">
						<IconButton icon={Pencil} label="Edit {variable.name}" small onclick={() => startEdit(variable)} />
						<IconButton icon={Trash} label="Delete {variable.name}" small variant="preset-tonal-error" onclick={() => remove(variable)} />
					</div>
				</li>
			{/each}
		</ul>
	{/if}

	<form class="grid gap-2 border-t border-surface-300-700 pt-3" onsubmit={add}>
		<div class="grid gap-2 sm:grid-cols-2">
			<input class="input font-mono" placeholder="NAME" bind:value={newName} required autocomplete="off" spellcheck="false" />
			<input
				class="input font-mono"
				type={newSecret ? 'password' : 'text'}
				placeholder="value"
				bind:value={newValue}
				autocomplete="off"
				spellcheck="false"
			/>
		</div>
		<div class="flex items-center justify-between gap-2">
			<label class="flex items-center gap-2 text-sm">
				<input type="checkbox" class="checkbox" bind:checked={newSecret} />
				Secret (encrypted, hidden)
			</label>
			<button class="btn btn-sm preset-filled-primary-500" type="submit"><Plus class="size-4" />Add</button>
		</div>
	</form>

	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}
</div>

<Modal bind:open={editOpen} title={editing ? `Edit ${editing.name}` : 'Edit variable'}>
	<form class="space-y-4" onsubmit={saveEdit}>
		<label class="label">
			<span class="label-text">Value</span>
			<input
				class="input font-mono"
				type={editSecret ? 'password' : 'text'}
				bind:value={editValue}
				placeholder={editing?.isSecret ? 'Leave empty to keep the current secret' : ''}
				autocomplete="off"
				spellcheck="false"
			/>
		</label>
		<label class="flex items-center gap-2 text-sm">
			<input type="checkbox" class="checkbox" bind:checked={editSecret} />
			Secret (encrypted, hidden)
		</label>
		{#if editing?.isSecret && !editSecret}
			<p class="text-xs text-warning-500">Type the value again to make this variable visible. Secrets are never shown.</p>
		{/if}
		<button class="btn preset-filled-primary-500" type="submit">Save</button>
	</form>
</Modal>
