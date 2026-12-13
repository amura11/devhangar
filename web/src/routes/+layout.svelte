<script lang="ts">
	import '../app.css';

	let { children } = $props();
</script>

<div class="min-h-screen bg-surface-50-950">
	<header class="flex items-center justify-between border-b border-surface-200-800 px-6 py-4">
		<a href="/" class="h4 font-bold">DevHangar</a>
		<nav class="flex gap-4 text-sm">
			<a href="/" class="anchor">Workspaces</a>
			<a href="/templates" class="anchor">Templates</a>
			<a href="/settings" class="anchor">Settings</a>
		</nav>
	</header>
	<main class="mx-auto max-w-5xl p-6">
		{@render children()}
	</main>
</div>
