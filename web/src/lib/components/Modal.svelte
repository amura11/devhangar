<script lang="ts">
	import X from '@lucide/svelte/icons/x';
	import type { Snippet } from 'svelte';

	let {
		open = $bindable(false),
		title,
		size = 'md',
		children
	}: { open: boolean; title: string; size?: 'md' | 'lg'; children: Snippet } = $props();

	let dialog: HTMLDialogElement;

	const widthClass = $derived(size === 'lg' ? 'max-w-4xl' : 'max-w-xl');

	$effect(() => {
		if (open && !dialog.open) {
			dialog.showModal();
		}

		if (!open && dialog.open) {
			dialog.close();
		}
	});

	function onBackdropClick(event: MouseEvent) {
		if (event.target === dialog) {
			open = false;
		}
	}
</script>

<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_noninteractive_element_interactions -->
<dialog
	bind:this={dialog}
	class="card preset-filled-surface-100-900 m-auto max-h-[90vh] w-full {widthClass} overflow-y-auto p-0 text-inherit backdrop:bg-black/60"
	onclose={() => (open = false)}
	onclick={onBackdropClick}
>
	{#if open}
		<div class="space-y-4 p-6">
			<div class="flex items-center justify-between gap-4">
				<h2 class="h4">{title}</h2>
				<button type="button" class="btn btn-sm preset-tonal" aria-label="Close" onclick={() => (open = false)}><X class="size-4" /></button>
			</div>
			{@render children()}
		</div>
	{/if}
</dialog>
