<script lang="ts">
	import Check from '@lucide/svelte/icons/check';
	import Monitor from '@lucide/svelte/icons/monitor';
	import Moon from '@lucide/svelte/icons/moon';
	import Palette from '@lucide/svelte/icons/palette';
	import Sun from '@lucide/svelte/icons/sun';
	import { themeState, themes, type ColorMode } from '$lib/theme.svelte';

	let open = $state(false);
	let root: HTMLDivElement;

	const modes: { id: ColorMode; label: string; icon: typeof Sun }[] = [
		{ id: 'light', label: 'Light', icon: Sun },
		{ id: 'dark', label: 'Dark', icon: Moon },
		{ id: 'system', label: 'System', icon: Monitor }
	];

	function onWindowClick(event: MouseEvent) {
		if (open && !root.contains(event.target as Node)) {
			open = false;
		}
	}

	function onKeydown(event: KeyboardEvent) {
		if (event.key === 'Escape') {
			open = false;
		}
	}
</script>

<svelte:window onclick={onWindowClick} onkeydown={onKeydown} />

<div class="relative" bind:this={root}>
	<button
		type="button"
		class="btn-icon preset-tonal"
		aria-label="Theme"
		title="Theme"
		aria-expanded={open}
		onclick={() => (open = !open)}
	>
		<Palette class="size-5" />
	</button>

	{#if open}
		<div class="card preset-filled-surface-100-900 border-surface-300-700 absolute right-0 z-50 mt-2 w-60 space-y-4 border p-3 shadow-xl">
			<div class="space-y-1">
				<p class="text-xs font-medium uppercase opacity-60">Mode</p>
				<div class="grid grid-cols-3 gap-1">
					{#each modes as mode (mode.id)}
						{@const Icon = mode.icon}
						<button
							type="button"
							class="btn btn-sm flex-col gap-1 py-2 {themeState.mode === mode.id ? 'preset-filled-primary-500' : 'preset-tonal'}"
							aria-pressed={themeState.mode === mode.id}
							onclick={() => themeState.setMode(mode.id)}
						>
							<Icon class="size-4" />
							<span class="text-xs">{mode.label}</span>
						</button>
					{/each}
				</div>
			</div>

			<div class="space-y-1">
				<p class="text-xs font-medium uppercase opacity-60">Theme</p>
				<ul class="space-y-1">
					{#each themes as theme (theme.id)}
						<li>
							<button
								type="button"
								class="flex w-full items-center justify-between rounded-container px-2 py-1.5 text-sm hover:preset-tonal {themeState.theme === theme.id ? 'preset-tonal' : ''}"
								onclick={() => themeState.setTheme(theme.id)}
							>
								{theme.name}
								{#if themeState.theme === theme.id}
									<Check class="size-4" />
								{/if}
							</button>
						</li>
					{/each}
				</ul>
			</div>
		</div>
	{/if}
</div>
