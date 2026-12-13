<script lang="ts">
	import { api } from '$lib/api';
	import type { ComposeService } from '$lib/types';

	let { slug, status }: { slug: string; status: string } = $props();

	let services = $state<ComposeService[]>([]);

	$effect(() => {
		void status;

		api.getServices(slug).then((result) => (services = result)).catch(() => (services = []));
	});
</script>

{#if services.length > 0}
	<section class="card preset-filled-surface-100-900 space-y-2 p-4">
		<h2 class="h5">Compose services</h2>
		<ul class="space-y-1 text-sm">
			{#each services as service (service.containerName)}
				<li class="flex items-center justify-between gap-2">
					<span>
						{service.name}
						{#if service.isPrimary}<span class="badge preset-tonal">devcontainer</span>{/if}
						<span class="block text-xs opacity-60">{service.image}</span>
					</span>
					<span class="badge {service.state === 'running' ? 'preset-filled-success-500' : 'preset-tonal'}">{service.state}</span>
				</li>
			{/each}
		</ul>
	</section>
{/if}
