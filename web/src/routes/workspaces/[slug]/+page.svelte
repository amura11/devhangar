<script lang="ts">
	import Ban from '@lucide/svelte/icons/ban';
	import Copy from '@lucide/svelte/icons/copy';
	import Download from '@lucide/svelte/icons/download';
	import Eraser from '@lucide/svelte/icons/eraser';
	import FolderPen from '@lucide/svelte/icons/folder-pen';
	import Hammer from '@lucide/svelte/icons/hammer';
	import Play from '@lucide/svelte/icons/play';
	import RefreshCw from '@lucide/svelte/icons/refresh-cw';
	import RotateCw from '@lucide/svelte/icons/rotate-cw';
	import Square from '@lucide/svelte/icons/square';
	import Trash from '@lucide/svelte/icons/trash';
	import IconButton from '$lib/components/IconButton.svelte';
	import { goto } from '$app/navigation';
	import { page } from '$app/state';
	import { api } from '$lib/api';
	import { connectEvents, type EventConnection } from '$lib/events';
	import ConfigTab from '$lib/components/ConfigTab.svelte';
	import GitIndicator from '$lib/components/GitIndicator.svelte';
	import ConnectActions from '$lib/components/ConnectActions.svelte';
	import LogViewer from '$lib/components/LogViewer.svelte';
	import Modal from '$lib/components/Modal.svelte';
	import WorkspaceEnvironment from '$lib/components/WorkspaceEnvironment.svelte';
	import ServicesPanel from '$lib/components/ServicesPanel.svelte';
	import PortsPanel from '$lib/components/PortsPanel.svelte';
	import StatsPanel from '$lib/components/StatsPanel.svelte';
	import TerminalPanel from '$lib/components/TerminalPanel.svelte';
	import WorkspaceOptions from '$lib/components/WorkspaceOptions.svelte';
	import StatusBadge from '$lib/components/StatusBadge.svelte';
	import type { GitStatus, Operation, Workspace, WorkspaceAction, WorkspaceStatus } from '$lib/types';

	const slug = $derived(page.params.slug ?? '');

	let workspace = $state<Workspace | null>(null);
	let operations = $state<Operation[]>([]);
	let selectedOperationId = $state<string | null>(null);
	let logLines = $state<string[]>([]);
	let error = $state<string | null>(null);
	let gitStatus = $state<GitStatus | null>(null);
	let connection: EventConnection | null = null;
	let tab = $state<'overview' | 'terminal' | 'environment' | 'config'>('overview');
	let cpu = $state<number | null>(null);
	let memory = $state<number | null>(null);
	let memoryLimit = $state<number | null>(null);
	let duplicating = $state(false);
	let duplicateName = $state('');
	let duplicateRepoFolder = $state('');
	let renamingFolder = $state(false);
	let newRepoFolder = $state('');
	let watchedId: string | null = null;

	const hasDrift = $derived(workspace?.configSource === 'Detached' && workspace.repoHasConfig);
	const busyStatuses: WorkspaceStatus[] = ['Creating', 'Cloning', 'Building', 'Deleting'];
	const isBusy = $derived(workspace !== null && busyStatuses.includes(workspace.status));
	const selectedOperation = $derived(operations.find((o) => o.id === selectedOperationId));
	const canCancel = $derived(selectedOperation?.state === 'Running');

	async function refresh() {
		workspace = await api.getWorkspace(slug);
		watchStats();
		operations = await api.listOperations(workspace.id);
		await loadGitStatus(false);
	}

	async function loadGitStatus(fetchRemote: boolean) {
		try {
			gitStatus = await api.getGitStatus(slug, fetchRemote);
		} catch {
			// Not cloned yet, or the remote cannot be reached right now.
			gitStatus = null;
		}
	}

	async function showOperationLog(operationId: string) {
		selectedOperationId = operationId;
		logLines = [];

		await connection?.subscribeOperation(operationId);
		await loadOperationLog(operationId);
	}

	async function loadOperationLog(operationId: string) {
		const text = await api.getOperationLog(operationId);

		if (operationId !== selectedOperationId) {
			return;
		}

		logLines = text === '' ? [] : text.replace(/\n$/, '').split('\n');
	}

	async function onConnected(reconnected: boolean) {
		if (reconnected) {
			await refresh();
		}

		// Lines written before the subscription reached the server are only in the saved log.
		if (selectedOperationId) {
			await loadOperationLog(selectedOperationId);
		}
	}

	function appendLogLine(operationId: string, line: string, stream: string) {
		if (operationId !== selectedOperationId) {
			return;
		}

		logLines.push(stream === 'stderr' ? `[err] ${line}` : line);
	}

	function applyStatus(workspaceId: string, status: string, message: string | null) {
		if (workspace?.id !== workspaceId) {
			return;
		}

		workspace.status = status as WorkspaceStatus;
		workspace.statusMessage = message;
		watchStats();
	}

	async function runAction(action: WorkspaceAction) {
		error = null;

		try {
			const started = await api.runAction(slug, action);
			await refresh();
			await showOperationLog(started.operationId);
		} catch (e) {
			error = e instanceof Error ? e.message : 'Action failed';
		}
	}

	function applyStats(workspaceId: string, cpuPercent: number, memoryBytes: number, limitBytes: number) {
		if (workspace?.id === workspaceId) {
			cpu = cpuPercent;
			memory = memoryBytes;
			memoryLimit = limitBytes;
		}
	}

	function watchStats() {
		const id = workspace?.id ?? null;
		const running = workspace?.status === 'Running';

		if (watchedId && (watchedId !== id || !running)) {
			connection?.unsubscribeStats(watchedId);
			watchedId = null;
			cpu = null;
			memory = null;
		}

		if (id && running && watchedId === null) {
			connection?.subscribeStats(id);
			watchedId = id;
		}
	}

	function openDuplicate() {
		duplicateName = `${workspace?.displayName} copy`;
		duplicateRepoFolder = workspace?.repoFolder ?? '';
		duplicating = true;
	}

	async function duplicate(event: SubmitEvent) {
		event.preventDefault();

		try {
			const created = await api.duplicateWorkspace(slug, duplicateName, duplicateRepoFolder || null);
			duplicating = false;
			await goto(`/workspaces/${created.workspace.slug}?operation=${created.operationId}`);
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not duplicate';
			duplicating = false;
		}
	}

	async function startFromConfigTab() {
		tab = 'overview';
		await runAction('start');
	}

	function openRenameFolder() {
		newRepoFolder = workspace?.repoFolder ?? '';
		renamingFolder = true;
	}

	async function renameFolder(event: SubmitEvent) {
		event.preventDefault();
		error = null;

		try {
			const started = await api.renameRepoFolder(slug, newRepoFolder);
			renamingFolder = false;
			await refresh();
			await showOperationLog(started.operationId);
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not rename the folder';
			renamingFolder = false;
		}
	}

	async function deleteWorkspace() {
		if (!confirm('Delete this workspace and its container?')) {
			return;
		}

		const deleteFiles = confirm(
			'Also delete the cloned files?\n\nOK deletes them (unpushed work is lost). Cancel keeps them on disk.'
		);

		await api.deleteWorkspace(slug, !deleteFiles);
	}

	async function cancelSelected() {
		if (selectedOperationId) {
			await api.cancelOperation(selectedOperationId);
		}
	}

	async function onOperationFinished() {
		await refresh();
	}

	function removeWhenDeleted(workspaceId: string) {
		if (workspace?.id === workspaceId) {
			goto('/workspaces');
		}
	}

	async function start() {
		connection = connectEvents({
			onStatusChanged: applyStatus,
			onOperationLog: appendLogLine,
			onStats: applyStats,
			onOperationFinished,
			onWorkspaceDeleted: removeWhenDeleted,
			onConnected
		});

		await refresh();

		const fromQuery = page.url.searchParams.get('operation');
		const latest = operations.at(0)?.id;
		const toShow = fromQuery ?? latest;

		if (toShow) {
			await showOperationLog(toShow);
		}
	}

	$effect(() => {
		start().catch((e) => (error = e instanceof Error ? e.message : 'Could not load workspace'));

		return () => {
			connection?.close();
		};
	});
</script>

{#if workspace}
	<Modal bind:open={duplicating} title="Duplicate workspace">
		<form class="space-y-4" onsubmit={duplicate}>
			<label class="label">
				<span class="label-text">Name for the copy</span>
				<input class="input" bind:value={duplicateName} required />
			</label>
			<label class="label">
				<span class="label-text">Repo folder name</span>
				<input class="input" bind:value={duplicateRepoFolder} required />
			</label>
			<button class="btn preset-filled-primary-500" type="submit"><Copy class="size-4" />Duplicate</button>
		</form>
	</Modal>

	<Modal bind:open={renamingFolder} title="Rename repo folder">
		<form class="space-y-4" onsubmit={renameFolder}>
			<label class="label">
				<span class="label-text">Repo folder name</span>
				<input class="input" bind:value={newRepoFolder} required />
			</label>
			<div class="card preset-tonal-warning space-y-2 p-4 text-sm">
				<p>
					Renaming removes the container and creates it again from the new folder, starting it if it was running.
					Anything in the container outside the repo folder and its volumes is lost.
				</p>
				<p>
					The path inside the container changes to /workspaces/{newRepoFolder || '…'}, so tools that keep history by
					folder path (such as Claude Code) may lose their history for this workspace.
				</p>
			</div>
			<button class="btn preset-filled-warning-500" type="submit"><FolderPen class="size-4" />Rename and recreate</button>
		</form>
	</Modal>

	<div class="mb-6 flex flex-wrap items-start justify-between gap-4">
		<div class="min-w-0 space-y-2">
			<div>
				<h1 class="h3">{workspace.displayName}</h1>
				<p class="text-sm break-all opacity-70">{workspace.repoUrl}{workspace.branch ? ` @ ${workspace.branch}` : ''}</p>
				<p class="text-xs opacity-60">Folder: {workspace.repoFolder}</p>
			</div>

			<div class="flex flex-wrap items-center gap-3">
				<StatusBadge status={workspace.status} />
				<StatsPanel {cpu} {memory} limit={memoryLimit} />
				<span class="inline-flex items-center gap-1">
					<GitIndicator status={gitStatus} />
					<IconButton icon={RefreshCw} label="Check remote" small onclick={() => loadGitStatus(true)} />
				</span>
			</div>
		</div>

		<div class="flex flex-col items-end gap-3">
			<ConnectActions {slug} />

			<div class="flex flex-wrap items-center justify-end gap-2">
				<IconButton icon={Play} label="Start" disabled={isBusy} onclick={() => runAction('start')} />
				<IconButton icon={Square} label="Stop" disabled={isBusy} onclick={() => runAction('stop')} />
				<IconButton icon={RotateCw} label="Restart" disabled={isBusy} onclick={() => runAction('restart')} />
				<IconButton icon={Hammer} label="Rebuild" disabled={isBusy} onclick={() => runAction('rebuild')} />
				<IconButton icon={Eraser} label="Rebuild (no cache)" disabled={isBusy} onclick={() => runAction('rebuild-no-cache')} />
				<IconButton icon={Download} label="Pull" disabled={isBusy} onclick={() => runAction('pull')} />
				<IconButton icon={Copy} label="Duplicate" disabled={isBusy} onclick={openDuplicate} />
				<IconButton icon={FolderPen} label="Rename folder" disabled={isBusy} onclick={openRenameFolder} />
				<IconButton icon={Trash} label="Delete" variant="preset-tonal-error" disabled={isBusy} onclick={deleteWorkspace} />
			</div>
		</div>
	</div>

	{#if workspace.statusMessage}
		<p class="mb-4 text-sm text-error-500">{workspace.statusMessage}</p>
	{/if}
	{#if error}
		<p class="mb-4 text-sm text-error-500">{error}</p>
	{/if}

	{#if hasDrift}
		<button class="mb-4 badge preset-filled-warning-500" onclick={() => (tab = 'config')}>
			Repo now has its own devcontainer config — switch?
		</button>
	{/if}

	<div class="mb-4 flex gap-2 border-b border-surface-200-800">
		<button class="btn btn-sm {tab === 'overview' ? 'preset-tonal' : ''}" onclick={() => (tab = 'overview')}>Overview</button>
		<button class="btn btn-sm {tab === 'terminal' ? 'preset-tonal' : ''}" onclick={() => (tab = 'terminal')}>Terminal</button>
		<button class="btn btn-sm {tab === 'environment' ? 'preset-tonal' : ''}" onclick={() => (tab = 'environment')}>Environment</button>
		<button class="btn btn-sm {tab === 'config' ? 'preset-tonal' : ''}" onclick={() => (tab = 'config')}>Config</button>
	</div>

	{#if tab === 'terminal'}
		{#if workspace.status === 'Running'}
			<TerminalPanel {slug} />
		{:else}
			<p class="text-sm opacity-70">Start the workspace to open a terminal.</p>
		{/if}
	{:else if tab === 'environment'}
		<WorkspaceEnvironment {slug} running={workspace.status === 'Running'} />
	{:else if tab === 'config'}
		<ConfigTab {workspace} onChanged={refresh} onStartRequested={startFromConfigTab} />
	{:else}
	<div class="grid gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(0,2fr)]">
		<div class="space-y-4">
			<ServicesPanel {slug} status={workspace.status} />
			<PortsPanel {slug} running={workspace.status === 'Running'} />
			{#key workspace.id}
				<WorkspaceOptions {workspace} onChanged={refresh} />
			{/key}
		</div>

		<section class="min-w-0 space-y-3">
			<div class="flex items-center justify-between gap-2">
				<h2 class="h5">Logs</h2>
				<div class="flex items-center gap-2">
					{#if canCancel}
						<IconButton icon={Ban} label="Cancel operation" small variant="preset-tonal-error" onclick={cancelSelected} />
					{/if}
					<select
						class="select w-auto min-w-0 max-w-full"
						value={selectedOperationId}
						onchange={(e) => showOperationLog(e.currentTarget.value)}
					>
						{#each operations as operation (operation.id)}
							<option value={operation.id}>
								{operation.kind} · {operation.state} · {new Date(operation.queuedAt).toLocaleString()}
							</option>
						{/each}
					</select>
				</div>
			</div>
			<LogViewer lines={logLines} />
		</section>
	</div>
	{/if}
{:else if error}
	<p class="card preset-filled-error-500 p-4">{error}</p>
{:else}
	<p class="opacity-70">Loading…</p>
{/if}
