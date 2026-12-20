<script lang="ts">
	import ListChecks from '@lucide/svelte/icons/list-checks';
	import Play from '@lucide/svelte/icons/play';
	import Plus from '@lucide/svelte/icons/plus';
	import Square from '@lucide/svelte/icons/square';
	import { api } from '$lib/api';
	import { connectEvents, type EventConnection } from '$lib/events';
	import GitStatusLine from '$lib/components/GitStatusLine.svelte';
	import NewWorkspaceModal from '$lib/components/NewWorkspaceModal.svelte';
	import StatusBadge from '$lib/components/StatusBadge.svelte';
	import WorkspaceMenu from '$lib/components/WorkspaceMenu.svelte';
	import type { GitStatus, Workspace, WorkspaceAction, WorkspaceStatus } from '$lib/types';

	let workspaces = $state<Workspace[]>([]);
	let creating = $state(false);
	let loading = $state(true);
	let error = $state<string | null>(null);
	let gitStatuses = $state<Record<string, GitStatus>>({});
	let selecting = $state(false);
	let selectedIds = $state<string[]>([]);
	let actionError = $state<string | null>(null);

	const busyStatuses: WorkspaceStatus[] = ['Creating', 'Cloning', 'Building', 'Deleting'];

	const selectedWorkspaces = $derived(workspaces.filter((w) => selectedIds.includes(w.id)));
	const startable = $derived(selectedWorkspaces.filter(isStartable));
	const stoppable = $derived(selectedWorkspaces.filter(isStoppable));

	function isStartable(workspace: Workspace) {
		return !busyStatuses.includes(workspace.status) && workspace.status !== 'Running';
	}

	function isStoppable(workspace: Workspace) {
		return workspace.status === 'Running';
	}

	function toggleSelecting() {
		selecting = !selecting;
		selectedIds = [];
	}

	function toggleSelected(workspace: Workspace) {
		if (selectedIds.includes(workspace.id)) {
			selectedIds = selectedIds.filter((id) => id !== workspace.id);
		} else {
			selectedIds = [...selectedIds, workspace.id];
		}
	}

	function selectAll() {
		selectedIds = workspaces.map((w) => w.id);
	}

	function selectNone() {
		selectedIds = [];
	}

	async function runWorkspaceAction(workspace: Workspace, action: WorkspaceAction) {
		actionError = null;

		try {
			await api.runAction(workspace.slug, action);
		} catch (e) {
			const message = e instanceof Error ? e.message : 'Action failed';
			actionError = `${workspace.displayName}: ${message}`;
		}
	}

	async function runBulkAction(targets: Workspace[], action: WorkspaceAction) {
		actionError = null;

		const results = await Promise.allSettled(targets.map((w) => api.runAction(w.slug, action)));
		const failures: string[] = [];

		results.forEach((result, index) => {
			if (result.status === 'rejected') {
				const message = result.reason instanceof Error ? result.reason.message : 'Action failed';
				failures.push(`${targets[index].displayName}: ${message}`);
			}
		});

		if (failures.length > 0) {
			actionError = failures.join('; ');
		}
	}

	async function load() {
		try {
			workspaces = await api.listWorkspaces();
			error = null;
			loadGitStatuses();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not load workspaces';
		} finally {
			loading = false;
		}
	}

	async function loadGitStatuses() {
		for (const workspace of workspaces) {
			try {
				gitStatuses[workspace.id] = await api.getGitStatus(workspace.slug);
			} catch {
				// Not cloned yet.
			}
		}
	}

	function applyStatus(workspaceId: string, status: string, message: string | null) {
		const workspace = workspaces.find((w) => w.id === workspaceId);

		if (!workspace) {
			return;
		}

		workspace.status = status as WorkspaceStatus;
		workspace.statusMessage = message;
	}

	function reloadAfterReconnect(reconnected: boolean) {
		if (reconnected) {
			load();
		}
	}

	function removeWorkspace(workspaceId: string) {
		workspaces = workspaces.filter((w) => w.id !== workspaceId);
		selectedIds = selectedIds.filter((id) => id !== workspaceId);
	}

	$effect(() => {
		load();
		const connection: EventConnection = connectEvents({
			onStatusChanged: applyStatus,
			onWorkspaceDeleted: removeWorkspace,
			onConnected: reloadAfterReconnect
		});

		return () => {
			connection.close();
		};
	});
</script>

<NewWorkspaceModal bind:open={creating} />

<div class="mb-6 flex items-center justify-between">
	<h1 class="h3">Workspaces</h1>
	<div class="flex items-center gap-2">
		{#if workspaces.length > 0}
			<button class="btn {selecting ? 'preset-filled-primary-500' : 'preset-tonal'}" aria-pressed={selecting} onclick={toggleSelecting}>
				<ListChecks class="size-4" />Select
			</button>
		{/if}
		<button class="btn preset-filled-primary-500" onclick={() => (creating = true)}><Plus class="size-4" />New workspace</button>
	</div>
</div>

{#if selecting}
	<div class="card preset-tonal mb-4 flex flex-wrap items-center gap-2 p-3">
		<span class="text-sm">{selectedIds.length} selected</span>
		<button class="btn btn-sm preset-tonal" onclick={selectAll}>Select all</button>
		<button class="btn btn-sm preset-tonal" onclick={selectNone}>Select none</button>
		<span class="grow"></span>
		<button class="btn btn-sm preset-filled-primary-500" disabled={startable.length === 0} onclick={() => runBulkAction(startable, 'start')}>
			<Play class="size-4" />Start ({startable.length})
		</button>
		<button class="btn btn-sm preset-filled-primary-500" disabled={stoppable.length === 0} onclick={() => runBulkAction(stoppable, 'stop')}>
			<Square class="size-4" />Stop ({stoppable.length})
		</button>
	</div>
{/if}

{#if actionError}
	<p class="card preset-filled-error-500 mb-4 p-3 text-sm">{actionError}</p>
{/if}

{#if error}
	<p class="card preset-filled-error-500 p-4">{error}</p>
{:else if loading}
	<p class="opacity-70">Loading…</p>
{:else if workspaces.length === 0}
	<div class="card preset-filled-surface-100-900 p-6">
		<p>No workspaces yet. Create one from a git repository that has a devcontainer.</p>
	</div>
{:else}
	<ul class="grid gap-4 md:grid-cols-2 2xl:grid-cols-3">
		{#each workspaces as workspace (workspace.id)}
			{@const selected = selectedIds.includes(workspace.id)}
			<li class="card preset-filled-surface-100-900 relative space-y-2 p-4 hover:preset-filled-surface-200-800 {selected ? 'outline-primary-500 outline-2 outline' : ''}">
				<div class="flex items-center justify-between gap-2">
					<div class="flex min-w-0 items-center gap-2">
						{#if selecting}
							<input
								type="checkbox"
								class="checkbox relative z-10"
								aria-label="Select {workspace.displayName}"
								checked={selected}
								onchange={() => toggleSelected(workspace)}
							/>
						{/if}
						{#if selecting}
							<button type="button" class="h5 truncate text-left after:absolute after:inset-0" onclick={() => toggleSelected(workspace)}>
								{workspace.displayName}
							</button>
						{:else}
							<a href="/workspaces/{workspace.slug}" class="h5 truncate after:absolute after:inset-0">{workspace.displayName}</a>
						{/if}
					</div>
					<div class="flex items-center gap-2">
						<StatusBadge status={workspace.status} />
						<WorkspaceMenu {workspace} onAction={runWorkspaceAction} />
					</div>
				</div>
				<p class="truncate text-sm opacity-70">{workspace.repoUrl}</p>
				<GitStatusLine status={gitStatuses[workspace.id] ?? null} class="relative z-10" />
				{#if workspace.configSource === 'Detached' && workspace.repoHasConfig}
					<span class="badge preset-filled-warning-500">Repo now has its own config</span>
				{/if}
				{#if workspace.statusMessage}
					<p class="text-sm text-error-500">{workspace.statusMessage}</p>
				{/if}
			</li>
		{/each}
	</ul>
{/if}
