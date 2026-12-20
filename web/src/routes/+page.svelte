<script lang="ts">
	import ArrowRight from '@lucide/svelte/icons/arrow-right';
	import Play from '@lucide/svelte/icons/play';
	import Plus from '@lucide/svelte/icons/plus';
	import RotateCw from '@lucide/svelte/icons/rotate-cw';
	import Square from '@lucide/svelte/icons/square';
	import { api } from '$lib/api';
	import { connectEvents, type EventConnection } from '$lib/events';
	import GitStatusLine from '$lib/components/GitStatusLine.svelte';
	import IconButton from '$lib/components/IconButton.svelte';
	import NewWorkspaceModal from '$lib/components/NewWorkspaceModal.svelte';
	import StatusBadge from '$lib/components/StatusBadge.svelte';
	import type { DiskUsageEntry, GitStatus, SystemStatus, Workspace, WorkspaceAction, WorkspaceStatus } from '$lib/types';

	interface UsageSample {
		cpu: number;
		memory: number;
	}

	const busyStatuses: WorkspaceStatus[] = ['Creating', 'Cloning', 'Building', 'Deleting'];
	const attentionStatuses: WorkspaceStatus[] = ['Error', 'NeedsConfig'];

	let workspaces = $state<Workspace[]>([]);
	let gitStatuses = $state<Record<string, GitStatus>>({});
	let usage = $state<Record<string, UsageSample>>({});
	let system = $state<SystemStatus | null>(null);
	let disk = $state<DiskUsageEntry[] | null>(null);
	let loading = $state(true);
	let creating = $state(false);
	let error = $state<string | null>(null);
	let actionError = $state<string | null>(null);

	let connection: EventConnection | null = null;
	let watchedIds = new Set<string>();

	const runningCount = $derived(workspaces.filter(isRunning).length);
	const busyCount = $derived(workspaces.filter(isBusy).length);
	const attentionCount = $derived(workspaces.filter(needsAttention).length);
	const totalCpu = $derived(sumUsage('cpu'));
	const totalMemory = $derived(sumUsage('memory'));

	function isRunning(workspace: Workspace) {
		return workspace.status === 'Running';
	}

	function isBusy(workspace: Workspace) {
		return busyStatuses.includes(workspace.status);
	}

	function needsAttention(workspace: Workspace) {
		return attentionStatuses.includes(workspace.status);
	}

	function sumUsage(field: keyof UsageSample): number {
		let total = 0;

		for (const sample of Object.values(usage)) {
			total += sample[field];
		}

		return total;
	}

	function formatMemory(bytes: number): string {
		const gigabytes = bytes / 1024 / 1024 / 1024;

		if (gigabytes >= 1) {
			return `${gigabytes.toFixed(1)} GB`;
		}

		return `${(bytes / 1024 / 1024).toFixed(0)} MB`;
	}

	function formatUsage(workspace: Workspace): string {
		const sample = usage[workspace.id];

		if (!sample) {
			return '';
		}

		return `${sample.cpu.toFixed(1)}% · ${formatMemory(sample.memory)}`;
	}

	function diskRow(type: string): DiskUsageEntry | undefined {
		return disk?.find((entry) => entry.type === type);
	}

	async function load() {
		try {
			workspaces = await api.listWorkspaces();
			error = null;
			loadGitStatuses();
			syncStatsSubscriptions();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not load workspaces';
		} finally {
			loading = false;
		}
	}

	async function loadSystem() {
		try {
			system = await api.getSystem();
		} catch {
			system = null;
		}
	}

	async function loadDisk() {
		try {
			disk = await api.getDiskUsage();
		} catch {
			disk = null;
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

	function syncStatsSubscriptions() {
		const runningIds = new Set(workspaces.filter(isRunning).map((workspace) => workspace.id));

		for (const id of runningIds) {
			if (!watchedIds.has(id)) {
				watchedIds.add(id);
				connection?.subscribeStats(id);
			}
		}

		for (const id of [...watchedIds]) {
			if (!runningIds.has(id)) {
				watchedIds.delete(id);
				delete usage[id];
				connection?.unsubscribeStats(id);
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
		syncStatsSubscriptions();
	}

	function applyStats(workspaceId: string, cpu: number, memory: number) {
		usage[workspaceId] = { cpu, memory };
	}

	function reloadAfterReconnect(reconnected: boolean) {
		if (reconnected) {
			load();
		}
	}

	function removeWorkspace(workspaceId: string) {
		workspaces = workspaces.filter((w) => w.id !== workspaceId);
		delete usage[workspaceId];
		watchedIds.delete(workspaceId);
	}

	async function runAction(workspace: Workspace, action: WorkspaceAction) {
		actionError = null;

		try {
			await api.runAction(workspace.slug, action);
		} catch (e) {
			const message = e instanceof Error ? e.message : 'Action failed';
			actionError = `${workspace.displayName}: ${message}`;
		}
	}

	$effect(() => {
		connection = connectEvents({
			onStatusChanged: applyStatus,
			onWorkspaceDeleted: removeWorkspace,
			onStats: applyStats,
			onConnected: reloadAfterReconnect
		});

		load();
		loadSystem();
		loadDisk();

		return () => {
			connection?.close();
			connection = null;
			watchedIds = new Set();
		};
	});
</script>

<NewWorkspaceModal bind:open={creating} />

<div class="mb-6 flex items-center justify-between">
	<h1 class="h3">Dashboard</h1>
	<button class="btn preset-filled-primary-500" onclick={() => (creating = true)}><Plus class="size-4" />New workspace</button>
</div>

<div class="mb-6 grid grid-cols-2 gap-4 lg:grid-cols-4">
	<div class="card preset-filled-surface-100-900 space-y-1 p-4">
		<p class="text-xs uppercase opacity-60">Workspaces</p>
		<p class="h3">{runningCount} <span class="text-base font-normal opacity-60">running of {workspaces.length}</span></p>
		<p class="text-xs opacity-70">
			{#if attentionCount > 0}
				<span class="text-error-500">{attentionCount} need attention</span>
			{:else if busyCount > 0}
				{busyCount} busy
			{:else}
				All good
			{/if}
		</p>
	</div>

	<div class="card preset-filled-surface-100-900 space-y-1 p-4">
		<p class="text-xs uppercase opacity-60">Running now</p>
		<p class="h3">{totalCpu.toFixed(1)}% <span class="text-base font-normal opacity-60">CPU</span></p>
		<p class="text-xs opacity-70">{formatMemory(totalMemory)} memory in use</p>
	</div>

	<div class="card preset-filled-surface-100-900 space-y-1 p-4">
		<p class="text-xs uppercase opacity-60">Docker</p>
		{#if system === null}
			<p class="h3 opacity-60">…</p>
		{:else if system.dockerVersion}
			<p class="h3">{system.dockerVersion}</p>
			<p class="text-xs text-success-500">Connected</p>
		{:else}
			<p class="h3 text-error-500">Unavailable</p>
			<p class="truncate text-xs opacity-70" title={system.dockerError ?? ''}>{system.dockerError}</p>
		{/if}
	</div>

	<div class="card preset-filled-surface-100-900 space-y-1 p-4">
		<p class="text-xs uppercase opacity-60">Docker disk</p>
		{#if disk === null}
			<p class="h3 opacity-60">…</p>
		{:else}
			{@const images = diskRow('Images')}
			{@const volumes = diskRow('Local Volumes')}
			<p class="h3">{images?.size ?? '–'} <span class="text-base font-normal opacity-60">images</span></p>
			<p class="text-xs opacity-70">
				{volumes?.size ?? '–'} volumes · {images?.reclaimable ?? '–'} reclaimable
			</p>
		{/if}
	</div>
</div>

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
	<section class="card preset-filled-surface-100-900 divide-y divide-surface-200-800">
		<div class="flex items-center justify-between p-4">
			<h2 class="h5">Workspaces</h2>
			<a href="/workspaces" class="btn btn-sm preset-tonal">All workspaces<ArrowRight class="size-4" /></a>
		</div>

		{#each workspaces as workspace (workspace.id)}
			<div class="flex flex-wrap items-center gap-x-4 gap-y-2 p-3 px-4">
				<a href="/workspaces/{workspace.slug}" class="min-w-40 flex-1 truncate font-medium hover:underline">
					{workspace.displayName}
				</a>

				<StatusBadge status={workspace.status} />

				<div class="hidden min-w-40 sm:block">
					<GitStatusLine status={gitStatuses[workspace.id] ?? null} compact />
				</div>

				<span class="hidden w-36 text-right text-xs opacity-70 md:block">{formatUsage(workspace)}</span>

				<div class="flex items-center gap-1">
					{#if isRunning(workspace)}
						<IconButton icon={RotateCw} label="Restart" small onclick={() => runAction(workspace, 'restart')} />
						<IconButton icon={Square} label="Stop" small onclick={() => runAction(workspace, 'stop')} />
					{:else}
						<IconButton icon={Play} label="Start" small disabled={isBusy(workspace)} onclick={() => runAction(workspace, 'start')} />
					{/if}
				</div>

				{#if workspace.statusMessage}
					<p class="basis-full text-sm text-error-500">{workspace.statusMessage}</p>
				{/if}
			</div>
		{/each}
	</section>
{/if}
