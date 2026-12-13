<script lang="ts">
	import ArrowDownToLine from '@lucide/svelte/icons/arrow-down-to-line';
	import { tick } from 'svelte';

	let { lines }: { lines: string[] } = $props();

	const bottomTolerance = 24;

	let container: HTMLElement;
	let wrap = $state(false);
	let follow = $state(true);

	async function scrollToEnd() {
		await tick();
		container.scrollTop = container.scrollHeight;
	}

	function jumpToEnd() {
		follow = true;
		scrollToEnd();
	}

	// Follow mode is decided by where the user last left the scrollbar, not by measuring
	// after new lines arrive (a burst of output would always look "far from the bottom").
	function onScroll() {
		const distanceFromBottom =
			container.scrollHeight - container.scrollTop - container.clientHeight;

		follow = distanceFromBottom <= bottomTolerance;
	}

	$effect(() => {
		lines.length;
		wrap;

		if (follow) {
			scrollToEnd();
		}
	});
</script>

<div class="min-w-0 space-y-1">
	<div class="flex items-center justify-end gap-4 text-xs">
		<label class="flex items-center gap-2 opacity-70">
			<input type="checkbox" class="checkbox" bind:checked={wrap} />
			Wrap lines
		</label>
		<label class="flex items-center gap-2 opacity-70">
			<input type="checkbox" class="checkbox" bind:checked={follow} />
			Follow
		</label>
		<button class="btn btn-sm preset-tonal" onclick={jumpToEnd}>
			<ArrowDownToLine class="size-4" />Jump to end
		</button>
	</div>
	<pre
		bind:this={container}
		onscroll={onScroll}
		class="max-h-96 min-h-32 max-w-full overflow-auto rounded-container bg-surface-950 p-3 font-mono text-xs text-surface-100"
		class:whitespace-pre-wrap={wrap}
		class:break-all={wrap}>{lines.join('\n')}</pre>
</div>
