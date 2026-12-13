<script lang="ts">
	import type { ConfigCommit, ConfigVersion } from '$lib/types';

	let {
		loadHistory,
		loadVersion,
		restore,
		onRestored,
		refreshKey = 0
	}: {
		loadHistory: () => Promise<ConfigCommit[]>;
		loadVersion: (sha: string) => Promise<ConfigVersion>;
		restore: (sha: string) => Promise<void>;
		onRestored: () => void;
		refreshKey?: number;
	} = $props();

	let commits = $state<ConfigCommit[]>([]);
	let selected = $state<ConfigVersion | null>(null);
	let error = $state<string | null>(null);

	async function refresh() {
		commits = await loadHistory();
		selected = null;
	}

	async function select(sha: string) {
		selected = await loadVersion(sha);
	}

	async function restoreSelected() {
		if (!selected) {
			return;
		}

		error = null;

		try {
			await restore(selected.sha);
			await refresh();
			onRestored();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not restore';
		}
	}

	function diffLineClass(line: string): string {
		if (line.startsWith('+') && !line.startsWith('+++')) {
			return 'text-success-500';
		}

		if (line.startsWith('-') && !line.startsWith('---')) {
			return 'text-error-500';
		}

		return 'opacity-70';
	}

	$effect(() => {
		refreshKey;
		refresh().catch((e) => (error = e instanceof Error ? e.message : 'Could not load history'));
	});
</script>

<section class="space-y-3">
	<h3 class="h6">History</h3>

	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}

	{#if commits.length === 0}
		<p class="text-sm opacity-70">No saved versions yet.</p>
	{:else}
		<ul class="max-h-48 space-y-1 overflow-auto text-sm">
			{#each commits as commit (commit.sha)}
				<li>
					<button
						class="w-full rounded-container p-2 text-left hover:preset-tonal {selected?.sha === commit.sha
							? 'preset-tonal'
							: ''}"
						onclick={() => select(commit.sha)}
					>
						<span class="block truncate">{commit.message}</span>
						<span class="text-xs opacity-60">
							{commit.sha.slice(0, 7)} · {new Date(commit.committedAt).toLocaleString()}
						</span>
					</button>
				</li>
			{/each}
		</ul>
	{/if}

	{#if selected}
		<div class="space-y-2">
			<pre class="max-h-64 overflow-auto rounded-container bg-surface-950 p-3 font-mono text-xs">{#each selected.diff.split('\n') as line, index (index)}<span class={diffLineClass(line)}>{line}
</span>{/each}</pre>
			<button class="btn btn-sm preset-filled-primary-500" onclick={restoreSelected}>
				Restore this version
			</button>
		</div>
	{/if}
</section>
