<script lang="ts">
	import HelpIcon from '@lucide/svelte/icons/circle-question-mark';
	import CodeBlock from '$lib/components/CodeBlock.svelte';
	import IconButton from '$lib/components/IconButton.svelte';
	import SshSetupWizard from '$lib/components/SshSetupWizard.svelte';
	import { api } from '$lib/api';
	import type { ConnectInfo } from '$lib/types';

	let { slug }: { slug: string } = $props();

	let info = $state<ConnectInfo | null>(null);
	let wizardOpen = $state(false);

	async function load() {
		info = await api.getConnectInfo(slug);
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

		<div class="flex items-center gap-2">
			{#if info.vscodeUri}
				<a class="btn preset-filled-primary-500" href={info.vscodeUri}>Open in VS Code</a>
			{/if}

			<IconButton icon={HelpIcon} label="SSH setup guide" small onclick={() => (wizardOpen = true)} />
		</div>

		{#if info.cliCommand}
			<div class="space-y-1">
				<p class="text-sm opacity-70">Or run this on your computer:</p>
				<CodeBlock text={info.cliCommand} />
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

<SshSetupWizard bind:open={wizardOpen} onSaved={load} />
