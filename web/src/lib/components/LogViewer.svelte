<script lang="ts">
	import { tick } from 'svelte';

	let { lines }: { lines: string[] } = $props();

	let container: HTMLElement;

	async function scrollToEndWhenNearBottom() {
		const distanceFromBottom =
			container.scrollHeight - container.scrollTop - container.clientHeight;

		if (distanceFromBottom > 80) {
			return;
		}

		await tick();
		container.scrollTop = container.scrollHeight;
	}

	$effect(() => {
		lines.length;
		scrollToEndWhenNearBottom();
	});
</script>

<pre
	bind:this={container}
	class="max-h-96 min-h-32 overflow-auto rounded-container bg-surface-950 p-3 font-mono text-xs text-surface-100">{lines.join(
		'\n'
	)}</pre>
