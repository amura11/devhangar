<script lang="ts">
	import X from '@lucide/svelte/icons/x';
	import type { Snippet } from 'svelte';
	import IconButton from './IconButton.svelte';

	let {
		open = $bindable(false),
		title,
		size = 'md',
		children
	}: { open: boolean; title: string; size?: 'md' | 'lg'; children: Snippet } = $props();

	let dialog: HTMLDialogElement;

	const widthClass = $derived(size === 'lg' ? '[--dialog-max-width:56rem]' : '[--dialog-max-width:36rem]');

	$effect(() => {
		if (open && !dialog.open) {
			dialog.showModal();
		}

		if (!open && dialog.open) {
			dialog.close();
		}
	});
</script>

<dialog
	bind:this={dialog}
	closedby="any"
	class="dialog preset-filled-surface-100-900 animate-dialog max-h-[90vh] w-full overflow-y-auto p-6 {widthClass}"
	onclose={() => (open = false)}
>
	{#if open}
		<header class="flex items-center justify-between gap-4">
			<h2 class="h4">{title}</h2>
			<IconButton icon={X} label="Close" small onclick={() => (open = false)} />
		</header>

		<article class="space-y-4">
			{@render children()}
		</article>
	{/if}
</dialog>
