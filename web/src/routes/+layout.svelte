<script lang="ts">
	import '../app.css';
	import { page } from '$app/state';
	import ThemeMenu from '$lib/components/ThemeMenu.svelte';
	import { themeState } from '$lib/theme.svelte';
	import CircleArrowUp from '@lucide/svelte/icons/circle-arrow-up';
	import { api } from '$lib/api';
	import type { UpdateStatus } from '$lib/types';
	import Box from '@lucide/svelte/icons/box';
	import LayoutDashboard from '@lucide/svelte/icons/layout-dashboard';
	import LogOut from '@lucide/svelte/icons/log-out';
	import LayoutTemplate from '@lucide/svelte/icons/layout-template';
	import Settings from '@lucide/svelte/icons/settings';

	let { children } = $props();

	$effect(() => themeState.init());

	let updateAvailable = $state(false);
	let version = $state<string | null>(null);
	let canLogOut = $state(false);

	function applyStatus(status: UpdateStatus): void {
		version = status.version;
		updateAvailable = status.lastCheck?.updateAvailable === true;
	}

	async function logOut() {
		await api.logOut();
		location.assign('/login');
	}

	$effect(() => {
		api
			.getAuthStatus()
			.then((status) => (canLogOut = status.required && status.authenticated))
			.catch(() => (canLogOut = false));
	});

	/** The server decides when to look; this only asks what it found, now and every half hour. */
	$effect(() => {
		if (onLogin) {
			return;
		}

		const refresh = () =>
			api
				.getUpdateStatus()
				.then(applyStatus)
				.catch(() => (updateAvailable = false));

		refresh();
		const timer = setInterval(refresh, 30 * 60 * 1000);

		return () => clearInterval(timer);
	});

	const pathname = $derived(page.url.pathname);
	const onDashboard = $derived(pathname === '/');
	const onWorkspaces = $derived(pathname.startsWith('/workspaces'));
	const onTemplates = $derived(pathname.startsWith('/templates'));
	const onSettings = $derived(pathname.startsWith('/settings'));
	const onLogin = $derived(pathname.startsWith('/login'));

	function linkClass(active: boolean): string {
		const base = 'flex items-center gap-2 border-b-2 px-3 py-4 text-sm font-medium transition-colors';

		return active
			? `${base} border-primary-500 text-primary-500`
			: `${base} border-transparent opacity-70 hover:opacity-100`;
	}
</script>

<div class="flex min-h-screen flex-col bg-surface-50-950">
	{#if !onLogin}
		<header class="grid grid-cols-[1fr_auto_1fr] items-center border-b border-surface-200-800 px-6">
			<a href="/" class="py-3" aria-label="DevHangar">
				<img src="/brand/logo-horizontal-light.svg" alt="DevHangar" class="h-8 w-auto dark:hidden" />
				<img src="/brand/logo-horizontal-dark.svg" alt="" class="hidden h-8 w-auto dark:block" />
			</a>

			<nav class="flex gap-2" aria-label="Main">
				<a href="/" class={linkClass(onDashboard)} aria-current={onDashboard ? 'page' : undefined}>
					<LayoutDashboard class="size-5" />
					Dashboard
				</a>
				<a href="/workspaces" class={linkClass(onWorkspaces)} aria-current={onWorkspaces ? 'page' : undefined}>
					<Box class="size-5" />
					Workspaces
				</a>
				<a href="/templates" class={linkClass(onTemplates)} aria-current={onTemplates ? 'page' : undefined}>
					<LayoutTemplate class="size-5" />
					Templates
				</a>
			</nav>

			<div class="flex items-center justify-end gap-2">
				{#if updateAvailable}
					<a href="/settings#updates" class="btn-icon preset-filled-success-500" aria-label="Update available" title="Update available">
						<CircleArrowUp class="size-5" />
					</a>
				{/if}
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
				{#if canLogOut}
					<button class="btn-icon preset-tonal" onclick={logOut} aria-label="Sign out" title="Sign out">
						<LogOut class="size-5" />
					</button>
				{/if}
			</div>
		</header>
	{/if}
	<main class="mx-auto w-full max-w-[110rem] flex-1 p-6">
		{@render children()}
	</main>
	{#if !onLogin}
		<footer class="flex items-center justify-center gap-3 border-t border-surface-200-800 px-6 py-3 text-xs opacity-70">
			<span>DevHangar {version ?? ''}</span>
			{#if updateAvailable}
				<a href="/settings#updates" class="font-medium text-success-500 hover:underline">Update available</a>
			{/if}
		</footer>
	{/if}
</div>
