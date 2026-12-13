<script lang="ts">
	import type { WorkspaceStatus } from '$lib/types';

	let { status }: { status: WorkspaceStatus } = $props();

	const presets: Record<WorkspaceStatus, string> = {
		Creating: 'preset-filled-warning-500',
		Cloning: 'preset-filled-warning-500',
		NeedsConfig: 'preset-filled-tertiary-500',
		Building: 'preset-filled-warning-500',
		Running: 'preset-filled-success-500',
		Stopped: 'preset-filled-surface-500',
		Error: 'preset-filled-error-500',
		Deleting: 'preset-filled-error-500'
	};

	const labels: Partial<Record<WorkspaceStatus, string>> = { NeedsConfig: 'Needs config' };
</script>

<span class="badge {presets[status]}">{labels[status] ?? status}</span>
