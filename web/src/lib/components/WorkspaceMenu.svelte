<script lang="ts">
	import Download from '@lucide/svelte/icons/download';
	import EllipsisVertical from '@lucide/svelte/icons/ellipsis-vertical';
	import ExternalLink from '@lucide/svelte/icons/external-link';
	import Play from '@lucide/svelte/icons/play';
	import RotateCw from '@lucide/svelte/icons/rotate-cw';
	import Square from '@lucide/svelte/icons/square';
	import type { Workspace, WorkspaceAction, WorkspaceStatus } from '$lib/types';

	let {
		workspace,
		onAction
	}: {
		workspace: Workspace;
		onAction: (workspace: Workspace, action: WorkspaceAction) => void;
	} = $props();

	const busyStatuses: WorkspaceStatus[] = ['Creating', 'Cloning', 'Building', 'Deleting'];

	let open = $state(false);
	let root: HTMLDivElement;

	const isBusy = $derived(busyStatuses.includes(workspace.status));
	const isRunning = $derived(workspace.status === 'Running');

	function choose(action: WorkspaceAction) {
		open = false;
		onAction(workspace, action);
	}

	function onWindowClick(event: MouseEvent) {
		if (open && !root.contains(event.target as Node)) {
			open = false;
		}
	}

	function onKeydown(event: KeyboardEvent) {
		if (event.key === 'Escape') {
			open = false;
		}
	}
</script>

<svelte:window onclick={onWindowClick} onkeydown={onKeydown} />

<div class="relative {open ? 'z-20' : 'z-10'}" bind:this={root}>
	<button
		type="button"
		class="btn-icon btn-icon-sm preset-tonal"
		aria-label="Workspace actions"
		title="Workspace actions"
		aria-expanded={open}
		onclick={() => (open = !open)}
	>
		<EllipsisVertical class="size-4" />
	</button>

	{#if open}
		<ul class="card preset-filled-surface-100-900 border-surface-300-700 absolute right-0 z-50 mt-1 w-44 space-y-0.5 border p-1 shadow-xl">
			<li>
				<a href="/workspaces/{workspace.slug}" class="flex w-full items-center gap-2 rounded-container px-2 py-1.5 text-sm hover:preset-tonal">
					<ExternalLink class="size-4" />Open
				</a>
			</li>
			<li>
				<button type="button" class="flex w-full items-center gap-2 rounded-container px-2 py-1.5 text-sm hover:preset-tonal disabled:opacity-40" disabled={isBusy || isRunning} onclick={() => choose('start')}>
					<Play class="size-4" />Start
				</button>
			</li>
			<li>
				<button type="button" class="flex w-full items-center gap-2 rounded-container px-2 py-1.5 text-sm hover:preset-tonal disabled:opacity-40" disabled={isBusy || !isRunning} onclick={() => choose('stop')}>
					<Square class="size-4" />Stop
				</button>
			</li>
			<li>
				<button type="button" class="flex w-full items-center gap-2 rounded-container px-2 py-1.5 text-sm hover:preset-tonal disabled:opacity-40" disabled={isBusy} onclick={() => choose('restart')}>
					<RotateCw class="size-4" />Restart
				</button>
			</li>
			<li>
				<button type="button" class="flex w-full items-center gap-2 rounded-container px-2 py-1.5 text-sm hover:preset-tonal disabled:opacity-40" disabled={isBusy} onclick={() => choose('pull')}>
					<Download class="size-4" />Pull
				</button>
			</li>
		</ul>
	{/if}
</div>
