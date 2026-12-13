<script lang="ts">
	let { cpu, memory, limit }: { cpu: number | null; memory: number | null; limit: number | null } = $props();

	function megabytes(bytes: number): string {
		return `${(bytes / 1024 / 1024).toFixed(0)} MB`;
	}
</script>

{#if cpu !== null && memory !== null}
	<span class="text-xs opacity-80">
		CPU {cpu.toFixed(1)}% · Memory {megabytes(memory)}{limit ? ` / ${megabytes(limit)}` : ''}
	</span>
{/if}
