<script lang="ts">
	import Cpu from '@lucide/svelte/icons/cpu';
	import MemoryStick from '@lucide/svelte/icons/memory-stick';

	let { cpu, memory, limit }: { cpu: number | null; memory: number | null; limit: number | null } = $props();

	const memoryText = $derived(describeMemory());

	function megabytes(bytes: number): string {
		return `${(bytes / 1024 / 1024).toFixed(0)} MB`;
	}

	function describeMemory(): string {
		if (memory === null) {
			return '';
		}

		if (!limit) {
			return megabytes(memory);
		}

		return `${megabytes(memory)} / ${megabytes(limit)}`;
	}
</script>

{#if cpu !== null && memory !== null}
	<span class="inline-flex items-center gap-1 text-sm opacity-80" title="CPU">
		<Cpu class="size-4" />{cpu.toFixed(1)}%
	</span>
	<span class="inline-flex items-center gap-1 text-sm opacity-80" title="Memory">
		<MemoryStick class="size-4" />{memoryText}
	</span>
{/if}
