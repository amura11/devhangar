<script lang="ts">
	import Plus from '@lucide/svelte/icons/plus';
	import Trash from '@lucide/svelte/icons/trash';
	import { api } from '$lib/api';
	import IconButton from '$lib/components/IconButton.svelte';
	import type { SshServerInfo } from '$lib/types';

	let { embedded = false }: { embedded?: boolean } = $props();

	const keyFileName = 'devhangar_ed25519';

	let info = $state<SshServerInfo | null>(null);
	let host = $state(location.hostname);
	let port = $state(2222);
	let alias = $state('devhangar');
	let newLabel = $state('');
	let newPublicKey = $state('');
	let generateLabel = $state('');
	let justGenerated = $state(false);
	let copied = $state(false);
	let error = $state<string | null>(null);

	const configSnippet = $derived(
		info
			? [
					`Host ${alias}`,
					`    HostName ${host}`,
					`    Port ${port}`,
					`    User ${info.user}`,
					`    IdentityFile ~/.ssh/${keyFileName}`
				].join('\n')
			: ''
	);

	async function load() {
		const loaded = await api.getSshInfo();
		const settings = await api.getSettings();

		info = loaded;
		port = loaded.port;
		alias = settings.sshHostAlias || loaded.defaultAlias;
	}

	async function refresh() {
		info = await api.getSshInfo();
	}

	async function addKey(event: SubmitEvent) {
		event.preventDefault();
		error = null;

		try {
			await api.addSshKey(newLabel, newPublicKey);
			newLabel = '';
			newPublicKey = '';
			await refresh();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not add the key';
		}
	}

	async function generateKey() {
		error = null;

		try {
			const generated = await api.generateSshKey(generateLabel);
			download(keyFileName, generated.privateKey);
			generateLabel = '';
			justGenerated = true;
			await refresh();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not generate a key';
		}
	}

	async function removeKey(id: string) {
		error = null;

		try {
			await api.removeSshKey(id);
			await refresh();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not remove the key';
		}
	}

	/** The private key is only ever in this response, so it goes straight to a file. */
	function download(fileName: string, text: string) {
		const url = URL.createObjectURL(new Blob([text.endsWith('\n') ? text : text + '\n'], { type: 'text/plain' }));
		const link = document.createElement('a');
		link.href = url;
		link.download = fileName;
		link.click();
		URL.revokeObjectURL(url);
	}

	async function copySnippet() {
		await navigator.clipboard.writeText(configSnippet);
		copied = true;
		setTimeout(() => (copied = false), 2000);
	}

	$effect(() => {
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not load the SSH server'));
	});
</script>

<section class={embedded ? 'space-y-4' : 'card preset-filled-surface-100-900 space-y-4 p-6'}>
	{#if !embedded}
		<h2 class="h5">Connect VS Code</h2>
	{/if}

	{#if info && !info.enabled}
		<p class="text-sm opacity-80">
			The built-in SSH server is turned off (<code>DEVHANGAR_SSH_PORT=0</code>). VS Code then connects through the host's own
			SSH: set the SSH host alias above to the name in your <code>~/.ssh/config</code>.
		</p>
	{:else if info}
		<p class="text-xs opacity-70">
			DevHangar has its own SSH server, separate from the host's. Add your computer's key, paste the entry below into
			<code>~/.ssh/config</code>, and the Open in VS Code links work.
		</p>

		<p class="text-sm">
			{#if info.running}
				<span class="text-success-500">Running</span> on port {info.port} inside the container.
			{:else}
				<span class="text-warning-500">Not running.</span>
				{info.error ?? 'It is still starting.'}
			{/if}
			{#if info.hostKeyFingerprint}
				<span class="block text-xs opacity-70">Host key: {info.hostKeyFingerprint}</span>
			{/if}
		</p>

		<div class="space-y-2 border-t border-surface-300-700 pt-4">
			<h3 class="text-sm font-semibold">1. Allow your computer</h3>

			{#if info.keys.length > 0}
				<ul class="space-y-1 text-sm">
					{#each info.keys as key (key.id)}
						<li class="flex items-center justify-between gap-2">
							<span>
								{key.label || 'unnamed key'}
								<span class="block text-xs opacity-60">{key.type} · {key.fingerprint}</span>
							</span>
							<IconButton icon={Trash} label="Remove key" small variant="preset-tonal-error" onclick={() => removeKey(key.id)} />
						</li>
					{/each}
				</ul>
			{:else}
				<p class="text-xs opacity-70">No computer is allowed yet.</p>
			{/if}

			<form class="grid gap-2" onsubmit={addKey}>
				<input class="input" placeholder="Name (for example Work laptop)" bind:value={newLabel} />
				<textarea
					class="textarea font-mono text-xs"
					rows="3"
					placeholder="Paste a public key (the line from ~/.ssh/id_ed25519.pub)"
					bind:value={newPublicKey}
					required
				></textarea>
				<button class="btn preset-tonal" type="submit"><Plus class="size-4" />Add key</button>
			</form>

			<div class="flex flex-wrap items-center gap-2">
				<input class="input w-56" placeholder="Name for a new key" bind:value={generateLabel} />
				<button class="btn preset-tonal" type="button" onclick={generateKey}>Make a key for me</button>
			</div>
			<p class="text-xs opacity-70">
				No key on that computer yet? This makes one and downloads the private half as <code>{keyFileName}</code>. Put it in
				<code>~/.ssh/</code> (on Mac or Linux also run <code>chmod 600 ~/.ssh/{keyFileName}</code>). It is not kept here, so
				download it only once.
			</p>
			{#if justGenerated}
				<p class="text-xs text-success-500">Key downloaded and allowed.</p>
			{/if}
		</div>

		<div class="space-y-2 border-t border-surface-300-700 pt-4">
			<h3 class="text-sm font-semibold">2. Add this to ~/.ssh/config on that computer</h3>
			<div class="grid gap-2 sm:grid-cols-3">
				<label class="label">
					<span class="label-text">Host name or IP</span>
					<input class="input" bind:value={host} />
				</label>
				<label class="label">
					<span class="label-text">Port</span>
					<input class="input" type="number" min="1" max="65535" bind:value={port} />
				</label>
				<label class="label">
					<span class="label-text">Alias</span>
					<input class="input" bind:value={alias} />
				</label>
			</div>
			<pre class="overflow-x-auto rounded bg-surface-200-800 p-3 text-xs">{configSnippet}</pre>
			<button class="btn btn-sm preset-tonal" type="button" onclick={copySnippet}>{copied ? 'Copied' : 'Copy'}</button>
			<p class="text-xs opacity-70">
				Use the address you reach DevHangar at, and the port that is published on the host if you changed it. The alias is also
				used by the Open in VS Code links: leave the SSH host alias above empty to use <code>{info.defaultAlias}</code>, or set
				it to the same name.
			</p>
		</div>
	{/if}

	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}
</section>
