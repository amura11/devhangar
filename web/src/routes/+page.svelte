<script lang="ts">
	import Plus from '@lucide/svelte/icons/plus';
	import { api } from '$lib/api';
	import { connectEvents, type EventConnection } from '$lib/events';
	import GitIndicator from '$lib/components/GitIndicator.svelte';
	import NewWorkspaceModal from '$lib/components/NewWorkspaceModal.svelte';
	import StatusBadge from '$lib/components/StatusBadge.svelte';
	import type { GitStatus, Workspace, WorkspaceStatus } from '$lib/types';

	let workspaces = $state<Workspace[]>([]);
	let creating = $state(false);
	let loading = $state(true);
	let error = $state<string | null>(null);
	let gitStatuses = $state<Record<string, GitStatus>>({});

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

	function removeWorkspace(workspaceId: string) {
		workspaces = workspaces.filter((w) => w.id !== workspaceId);
	}

	$effect(() => {
		let connection: EventConnection | null = null;

		load();
		connectEvents({ onStatusChanged: applyStatus, onWorkspaceDeleted: removeWorkspace })
			.then((c) => (connection = c))
			.catch(() => {});

		return () => {
			connection?.close();
		};
	});
</script>

<NewWorkspaceModal bind:open={creating} />

<div class="mb-6 flex items-center justify-between">
	<h1 class="h3">Workspaces</h1>
	<button class="btn preset-filled-primary-500" onclick={() => (creating = true)}><Plus class="size-4" />New workspace</button>
</div>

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
			<li>
				<a
					href="/workspaces/{workspace.slug}"
					class="card preset-filled-surface-100-900 block space-y-2 p-4 hover:preset-filled-surface-200-800"
				>
					<div class="flex items-center justify-between gap-2">
						<span class="h5 truncate">{workspace.displayName}</span>
						<StatusBadge status={workspace.status} />
					</div>
					<p class="truncate text-sm opacity-70">{workspace.repoUrl}</p>
					<GitIndicator status={gitStatuses[workspace.id] ?? null} />
					{#if workspace.configSource === 'Detached' && workspace.repoHasConfig}
						<span class="badge preset-filled-warning-500">Repo now has its own config</span>
					{/if}
					{#if workspace.statusMessage}
						<p class="text-sm text-error-500">{workspace.statusMessage}</p>
					{/if}
				</a>
			</li>
		{/each}
	</ul>
{/if}
