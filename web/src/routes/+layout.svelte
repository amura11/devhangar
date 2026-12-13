<script lang="ts">
	import '../app.css';
	import { page } from '$app/state';
	import ThemeMenu from '$lib/components/ThemeMenu.svelte';
	import { themeState } from '$lib/theme.svelte';
	import Box from '@lucide/svelte/icons/box';
	import LayoutTemplate from '@lucide/svelte/icons/layout-template';
	import Settings from '@lucide/svelte/icons/settings';

	let { children } = $props();

	$effect(() => themeState.init());

	const pathname = $derived(page.url.pathname);
	const onWorkspaces = $derived(pathname === '/' || pathname.startsWith('/workspaces'));
	const onTemplates = $derived(pathname.startsWith('/templates'));
	const onSettings = $derived(pathname.startsWith('/settings'));

	function linkClass(active: boolean): string {
		const base = 'flex items-center gap-2 border-b-2 px-3 py-4 text-sm font-medium transition-colors';

		return active
			? `${base} border-primary-500 text-primary-500`
			: `${base} border-transparent opacity-70 hover:opacity-100`;
	}
</script>

<div class="min-h-screen bg-surface-50-950">
	<header class="grid grid-cols-[1fr_auto_1fr] items-center border-b border-surface-200-800 px-6">
		<a href="/" class="py-3" aria-label="DevHangar">
			<img src="/brand/logo-horizontal-light.svg" alt="DevHangar" class="h-8 w-auto dark:hidden" />
			<img src="/brand/logo-horizontal-dark.svg" alt="" class="hidden h-8 w-auto dark:block" />
		</a>

		<nav class="flex gap-2" aria-label="Main">
			<a href="/" class={linkClass(onWorkspaces)} aria-current={onWorkspaces ? 'page' : undefined}>
				<Box class="size-5" />
				Workspaces
			</a>
			<a href="/templates" class={linkClass(onTemplates)} aria-current={onTemplates ? 'page' : undefined}>
				<LayoutTemplate class="size-5" />
				Templates
			</a>
		</nav>

		<div class="flex items-center justify-end gap-2">
			<ThemeMenu />
			<a
				href="/settings"
				class="btn-icon {onSettings ? 'preset-filled-primary-500' : 'preset-tonal'}"
				aria-label="Settings"
				title="Settings"
				aria-current={onSettings ? 'page' : undefined}
			>
				<Settings class="size-5" />
			</a>
		</div>
	</header>
	<main class="mx-auto max-w-[110rem] p-6">
		{@render children()}
	</main>
</div>
