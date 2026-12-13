<script lang="ts">
	import type { GitStatus } from '$lib/types';

	let { status }: { status: GitStatus | null } = $props();
</script>

{#if status}
	<span class="inline-flex flex-wrap items-center gap-2 text-sm">
		<span class="badge preset-tonal">{status.branch ?? 'detached HEAD'}</span>
		{#if status.isDirty}
			<span class="badge preset-filled-warning-500" title="Uncommitted changes">dirty</span>
		{/if}
		{#if status.ahead > 0}
			<span class="badge preset-tonal" title="Commits not pushed">↑{status.ahead}</span>
		{/if}
		{#if status.behind > 0}
			<span class="badge preset-tonal" title="Commits to pull">↓{status.behind}</span>
		{/if}
		{#if !status.isDirty && status.ahead === 0 && status.behind === 0}
			<span class="opacity-60">clean</span>
		{/if}
	</span>
{/if}
