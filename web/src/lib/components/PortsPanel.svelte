<script lang="ts">
	import { api } from '$lib/api';
	import type { PortView } from '$lib/types';

	let { slug, running }: { slug: string; running: boolean } = $props();

	let ports = $state<PortView[]>([]);

	$effect(() => {
		if (!running) {
			ports = [];

			return;
		}

		api.getPorts(slug).then((result) => (ports = result)).catch(() => (ports = []));
	});
</script>

<section class="card preset-filled-surface-100-900 space-y-2 p-4">
	<h2 class="h5">Ports</h2>
	{#if ports.length === 0}
		<p class="text-xs opacity-70">No ports published or forwarded.</p>
	{:else}
		<ul class="space-y-1 text-sm">
			{#each ports as port (`${port.port}/${port.protocol}`)}
				<li>
					{port.port}/{port.protocol}
					{#if port.hostPort}→ host {port.hostPort}{/if}
					<span class="opacity-60">· {port.source}</span>
				</li>
			{/each}
		</ul>
		<p class="text-xs opacity-70">Forwarded ports are reached through your editor's SSH connection.</p>
	{/if}
</section>
