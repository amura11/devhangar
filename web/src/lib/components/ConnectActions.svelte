<script lang="ts">
	import KeyRound from '@lucide/svelte/icons/key-round';
	import SquareTerminal from '@lucide/svelte/icons/square-terminal';
	import CodeBlock from '$lib/components/CodeBlock.svelte';
	import Modal from '$lib/components/Modal.svelte';
	import SshSetupWizard from '$lib/components/SshSetupWizard.svelte';
	import { api } from '$lib/api';
	import type { ConnectInfo } from '$lib/types';

	let { slug }: { slug: string } = $props();

	let info = $state<ConnectInfo | null>(null);
	let wizardOpen = $state(false);
	let manualOpen = $state(false);

	const hasManualOptions = $derived(info !== null && (info.cliCommand !== null || info.manualSteps.length > 0));

	async function load() {
		info = await api.getConnectInfo(slug);
	}

	$effect(() => {
		load();
	});
</script>

<div class="flex flex-col items-end gap-1">
	<div class="flex flex-wrap items-center justify-end gap-2">
		{#if info?.vscodeUri}
			<a class="btn preset-filled-primary-500" href={info.vscodeUri}>Open in VS Code</a>
		{/if}

		<button type="button" class="btn btn-sm preset-tonal" onclick={() => (wizardOpen = true)}>
			<KeyRound class="size-4" />SSH setup
		</button>

		{#if hasManualOptions}
			<button type="button" class="btn btn-sm preset-tonal" onclick={() => (manualOpen = true)}>
				<SquareTerminal class="size-4" />Advanced
			</button>
		{/if}
	</div>

	{#if info?.warning}
		<p class="max-w-md text-right text-xs opacity-70">{info.warning}</p>
	{/if}
</div>

<SshSetupWizard bind:open={wizardOpen} onSaved={load} />

<Modal bind:open={manualOpen} title="Connect manually">
	{#if info}
		{#if info.cliCommand}
			<div class="space-y-2">
				<p class="text-sm">Run this on your computer to open the workspace in VS Code:</p>
				<CodeBlock text={info.cliCommand} />
			</div>
		{/if}

		{#if info.cliCommand && info.manualSteps.length > 0}
			<div class="flex items-center gap-3 text-xs uppercase opacity-60">
				<hr class="hr flex-1" />
				or
				<hr class="hr flex-1" />
			</div>
		{/if}

		{#if info.manualSteps.length > 0}
			<div class="space-y-2">
				<p class="text-sm">Connect from VS Code yourself:</p>
				<ol class="list-decimal space-y-1 pl-5 text-sm">
					{#each info.manualSteps as step (step)}
						<li>{step}</li>
					{/each}
				</ol>
			</div>
		{/if}
	{/if}
</Modal>
