<script lang="ts">
	import type { Component } from 'svelte';

	let {
		icon: Icon,
		label,
		variant = 'preset-tonal',
		small = false,
		disabled = false,
		type = 'button',
		onclick
	}: {
		icon: Component<{ class?: string }>;
		label: string;
		variant?: string;
		small?: boolean;
		disabled?: boolean;
		type?: 'button' | 'submit';
		onclick?: () => void;
	} = $props();
</script>

<button {type} class="btn-icon {small ? 'btn-icon-sm' : ''} {variant}" aria-label={label} title={label} {disabled} {onclick}>
	<Icon class={small ? 'size-4' : 'size-5'} />
</button>
