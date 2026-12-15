<script lang="ts">
	import Check from '@lucide/svelte/icons/check';
	import Copy from '@lucide/svelte/icons/copy';
	import HelpIcon from '@lucide/svelte/icons/circle-question-mark';
	import IconButton from '$lib/components/IconButton.svelte';
	import Modal from '$lib/components/Modal.svelte';
	import SshServerPanel from '$lib/components/SshServerPanel.svelte';
	import { api } from '$lib/api';
	import type { ConnectInfo } from '$lib/types';

	let { slug }: { slug: string } = $props();

	let info = $state<ConnectInfo | null>(null);
	let copied = $state(false);
	let helpOpen = $state(false);

	async function load() {
		info = await api.getConnectInfo(slug);
	}

	async function copyCommand() {
		if (!info?.cliCommand) {
			return;
		}

		await navigator.clipboard.writeText(info.cliCommand);
		copied = true;
		setTimeout(() => (copied = false), 1500);
	}

	$effect(() => {
		load();
	});
</script>

<section class="card preset-filled-surface-100-900 space-y-3 p-4">
	<h2 class="h5">Connect</h2>

	{#if info === null}
		<p class="text-sm opacity-70">Loading…</p>
	{:else}
		{#if info.warning}
			<p class="text-sm opacity-80">{info.warning}</p>
		{/if}

		{#if info.vscodeUri}
			<div class="flex items-center gap-2">
				<a class="btn preset-filled-primary-500" href={info.vscodeUri}>Open in VS Code</a>
				<IconButton icon={HelpIcon} label="How to connect VS Code" small onclick={() => (helpOpen = true)} />
			</div>
		{/if}

		{#if info.cliCommand}
			<div class="space-y-1">
				<p class="text-sm opacity-70">Or run this on your computer:</p>
				<div class="flex items-start gap-2">
					<code class="flex-1 rounded-container bg-surface-200-800 p-2 text-xs break-all">
						{info.cliCommand}
					</code>
					<IconButton icon={copied ? Check : Copy} label={copied ? 'Copied' : 'Copy command'} small onclick={copyCommand} />
				</div>
			</div>
		{/if}

		{#if info.manualSteps.length > 0}
			<details>
				<summary class="cursor-pointer text-sm">Manual steps</summary>
				<ol class="mt-2 list-decimal space-y-1 pl-5 text-sm">
					{#each info.manualSteps as step (step)}
						<li>{step}</li>
					{/each}
				</ol>
			</details>
		{/if}
	{/if}
</section>

<Modal bind:open={helpOpen} title="Connect VS Code" size="lg">
	<SshServerPanel embedded />
</Modal>
