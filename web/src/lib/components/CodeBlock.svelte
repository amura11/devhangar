<script lang="ts">
	import Check from '@lucide/svelte/icons/check';
	import Copy from '@lucide/svelte/icons/copy';
	import IconButton from '$lib/components/IconButton.svelte';
	import { copyText } from '$lib/clipboard';

	let { text }: { text: string } = $props();

	let copied = $state(false);
	let failed = $state(false);

	async function copy() {
		failed = false;
		copied = await copyText(text);
		failed = !copied;

		setTimeout(resetFeedback, 1500);
	}

	function resetFeedback() {
		copied = false;
		failed = false;
	}
</script>

<div class="space-y-1">
	<div class="flex items-start gap-2">
		<pre class="flex-1 rounded-container bg-surface-200-800 p-2 text-xs break-all whitespace-pre-wrap select-all">{text}</pre>
		<IconButton icon={copied ? Check : Copy} label={copied ? 'Copied' : 'Copy'} small onclick={copy} />
	</div>

	{#if failed}
		<p class="text-xs text-error-500">Could not copy automatically. Select the text above and copy it yourself.</p>
	{/if}
</div>
