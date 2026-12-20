<script lang="ts">
	import GitBranch from '@lucide/svelte/icons/git-branch';
	import RefreshCw from '@lucide/svelte/icons/refresh-cw';
	import { Portal, Tooltip } from '@skeletonlabs/skeleton-svelte';
	import IconButton from '$lib/components/IconButton.svelte';
	import { formatRelativeTime } from '$lib/relative-time';
	import type { GitStatus } from '$lib/types';

	let {
		status,
		compact = false,
		onRefresh,
		class: className = ''
	}: {
		status: GitStatus | null;
		/** Leaves the commit message to the popover and shows only how long ago it was made. */
		compact?: boolean;
		/** Shows a "Check remote" button that calls this. */
		onRefresh?: () => void;
		class?: string;
	} = $props();

	let now = $state(new Date());

	const lastCommit = $derived(status?.lastCommit ?? null);
	const shortSha = $derived(lastCommit ? lastCommit.sha.slice(0, 7) : null);
	const branchLabel = $derived(describeBranch(status, shortSha));
	const changesLabel = $derived(describeChanges(status));
	const committedAgo = $derived(lastCommit ? formatRelativeTime(new Date(lastCommit.committedAt), now) : null);

	function describeBranch(gitStatus: GitStatus | null, sha: string | null): string {
		if (gitStatus?.branch) {
			return gitStatus.branch;
		}

		if (sha) {
			return `detached at ${sha}`;
		}

		return 'detached HEAD';
	}

	function describeChanges(gitStatus: GitStatus | null): string {
		const count = gitStatus?.changedFileCount ?? 0;

		if (count === 0) {
			return 'No uncommitted changes';
		}

		if (count === 1) {
			return '1 uncommitted file';
		}

		return `${count} uncommitted files`;
	}

	function describeUpstream(gitStatus: GitStatus): string {
		if (!gitStatus.hasUpstream) {
			return 'No upstream branch';
		}

		if (gitStatus.ahead === 0 && gitStatus.behind === 0) {
			return 'Up to date with the upstream';
		}

		return `${gitStatus.ahead} to push, ${gitStatus.behind} to pull`;
	}

	$effect(() => {
		const timer = setInterval(() => {
			now = new Date();
		}, 60_000);

		return () => {
			clearInterval(timer);
		};
	});
</script>

{#if status}
	<div class="flex w-fit max-w-full min-w-0 flex-wrap items-center gap-x-3 gap-y-1 text-sm {className}">
		<!-- The branch keeps a group of its own so a switch-branch control can sit beside it. -->
		<div class="flex items-center gap-2">
			<Tooltip positioning={{ placement: 'bottom-start' }} openDelay={150} interactive>
				<Tooltip.Trigger class="btn btn-sm preset-tonal max-w-64 gap-1.5 font-mono">
					<GitBranch class="size-4 shrink-0" />
					<span class="truncate">{branchLabel}</span>
				</Tooltip.Trigger>
				<Portal>
					<Tooltip.Positioner>
						<Tooltip.Content class="card preset-filled-surface-100-900 max-w-md space-y-2 p-3 text-sm shadow-xl">
							<p class="font-mono font-semibold break-all">{branchLabel}</p>
							{#if lastCommit}
								<div>
									<p class="break-words">{lastCommit.subject}</p>
									<p class="text-xs opacity-70">
										<span class="font-mono">{shortSha}</span> · {committedAgo} · {new Date(lastCommit.committedAt).toLocaleString()}
									</p>
								</div>
							{:else}
								<p class="opacity-70">No commits yet</p>
							{/if}
							<p class="text-xs opacity-70">{changesLabel} · {describeUpstream(status)}</p>
						</Tooltip.Content>
					</Tooltip.Positioner>
				</Portal>
			</Tooltip>

			<span
				class="size-2.5 shrink-0 rounded-full {status.isDirty ? 'bg-warning-500' : 'bg-success-500'}"
				role="img"
				aria-label={changesLabel}
				title={changesLabel}
			></span>
		</div>

		{#if lastCommit && compact}
			<span class="shrink-0 text-xs opacity-70">{committedAgo}</span>
		{:else if lastCommit}
			<span class="flex min-w-0 flex-1 items-center gap-2 opacity-70">
				<span class="max-w-80 truncate" title={lastCommit.subject}>{lastCommit.subject}</span>
				<span class="shrink-0">· {committedAgo}</span>
			</span>
		{/if}

		{#if status.ahead > 0}
			<span class="badge preset-tonal" title="Commits not pushed">↑{status.ahead}</span>
		{/if}
		{#if status.behind > 0}
			<span class="badge preset-tonal" title="Commits to pull">↓{status.behind}</span>
		{/if}

		{#if onRefresh}
			<IconButton icon={RefreshCw} label="Check remote" small onclick={onRefresh} />
		{/if}
	</div>
{/if}
