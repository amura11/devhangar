<script lang="ts">
	import Apple from '@lucide/svelte/icons/apple';
	import Monitor from '@lucide/svelte/icons/monitor';
	import Terminal from '@lucide/svelte/icons/terminal';
	import { SegmentedControl, Steps } from '@skeletonlabs/skeleton-svelte';
	import type { Component } from 'svelte';
	import CodeBlock from './CodeBlock.svelte';
	import Modal from './Modal.svelte';
	import { api } from '$lib/api';
	import { downloadTextFile } from '$lib/download';
	import {
		appendConfigCommand,
		commonSshErrors,
		configBlock,
		defaultKeyPath,
		generateKeyCommand,
		generatedKeyFileName,
		installKeyCommand,
		placeDownloadedKeyCommand,
		showPublicKeyCommand,
		sshDirectory,
		testConnectionCommand,
		testDockerCommand,
		validateHostDetails,
		type ClientOs,
		type SshSetupInput
	} from '$lib/ssh-setup';
	import type { SshServerInfo } from '$lib/types';

	type StepId = 'key' | 'host' | 'install' | 'config' | 'test';
	type KeyChoice = 'have' | 'make' | 'allowed';

	let {
		open = $bindable(false),
		presetKeyId = null,
		onSaved,
		onKeysChanged
	}: { open: boolean; presetKeyId?: string | null; onSaved?: () => void; onKeysChanged?: () => void } = $props();

	const stepTitles: Record<StepId, string> = {
		key: 'Your key',
		host: 'Host details',
		install: 'Install the key',
		config: 'SSH config',
		test: 'Test it'
	};
	const osOptions: { value: ClientOs; label: string; icon: Component<{ class?: string }> }[] = [
		{ value: 'linux', label: 'Linux', icon: Terminal },
		{ value: 'macos', label: 'macOS', icon: Apple },
		{ value: 'windows', label: 'Windows', icon: Monitor }
	];

	let step = $state(0);
	let info = $state<SshServerInfo | null>(null);
	let os = $state<ClientOs>(detectOs());
	let keyChoice = $state<KeyChoice>('make');
	let selectedKeyId = $state('');
	let keyPath = $state(defaultKeyPath);
	let keyAllowed = $state(false);
	let keyLabel = $state('');
	let publicKey = $state('');
	let working = $state(false);
	let alias = $state('');
	let host = $state('');
	let user = $state('');
	let port = $state('22');
	let savedAlias = $state('');
	let aliasMessage = $state<string | null>(null);
	let error = $state<string | null>(null);

	const builtIn = $derived(info?.enabled === true);
	const stepIds = $derived<StepId[]>(builtIn ? ['key', 'host', 'config', 'test'] : ['key', 'host', 'install', 'config', 'test']);
	const input = $derived<SshSetupInput>({ os, keyPath, alias, host, user, port });
	const hostError = $derived(validateHostDetails(input));
	const keyPathMissing = $derived(keyPath.trim() === '');
	const currentAlias = $derived(savedAlias || (builtIn ? (info?.defaultAlias ?? '') : ''));
	const aliasDiffers = $derived(alias.trim() !== '' && alias.trim() !== currentAlias);
	const allowedKeys = $derived(builtIn && info !== null ? info.keys : []);

	$effect(() => {
		if (open) {
			start();
		}
	});

	function detectOs(): ClientOs {
		const agent = navigator.userAgent.toLowerCase();

		if (agent.includes('windows')) {
			return 'windows';
		}

		if (agent.includes('mac')) {
			return 'macos';
		}

		return 'linux';
	}

	async function start() {
		step = 0;
		error = null;
		aliasMessage = null;
		keyAllowed = false;
		publicKey = '';

		try {
			const loaded = await api.getSshInfo();
			const settings = await api.getSettings();

			info = loaded;
			savedAlias = settings.sshHostAlias ?? '';
			alias = alias || savedAlias || (loaded.enabled ? loaded.defaultAlias : '');
			host = host || window.location.hostname;

			if (loaded.enabled) {
				user = loaded.user;
				port = String(loaded.port);
			}

			restoreKeyChoice();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not load the SSH server details';
		}
	}

	function isStepValid(index: number): boolean {
		const id = stepIds[index];

		if (id === 'key') {
			return !keyPathMissing && (!builtIn || keyAllowed);
		}

		if (id === 'host') {
			return hostError === null;
		}

		return true;
	}

	function onStepChange(details: { step: number }) {
		step = details.step;
	}

	function onOsChange(details: { value: string | null }) {
		if (details.value === 'linux' || details.value === 'macos' || details.value === 'windows') {
			os = details.value;
		}
	}

	/** Opened from a key in the list: start with that key picked. Otherwise keep the last choice if it still applies. */
	function restoreKeyChoice() {
		if (presetKeyId) {
			keyChoice = 'allowed';
			selectAllowedKey(presetKeyId);
			return;
		}

		if (keyChoice === 'allowed') {
			selectAllowedKey(selectedKeyId);
		}
	}

	function chooseKey(choice: KeyChoice) {
		keyChoice = choice;
		keyAllowed = false;
		error = null;

		if (choice === 'make') {
			keyPath = defaultKeyPath;
		}

		if (choice === 'allowed') {
			selectAllowedKey(selectedKeyId);
		}
	}

	function choiceClass(choice: KeyChoice): string {
		return keyChoice === choice ? 'preset-filled-primary-500' : 'preset-tonal';
	}

	function selectAllowedKey(id: string) {
		const key = allowedKeys.find((candidate) => candidate.id === id);

		if (!key) {
			selectedKeyId = '';
			keyAllowed = false;
			return;
		}

		selectedKeyId = key.id;
		keyLabel = key.label;
		keyAllowed = true;
	}

	function onAllowedKeyChange(event: Event & { currentTarget: HTMLSelectElement }) {
		selectAllowedKey(event.currentTarget.value);
	}

	async function keysChanged() {
		info = await api.getSshInfo();
		onKeysChanged?.();
	}

	async function createKey() {
		working = true;
		error = null;

		try {
			const generated = await api.generateSshKey(keyLabel.trim());
			downloadTextFile(generatedKeyFileName, generated.privateKey);
			keyPath = defaultKeyPath;
			keyAllowed = true;
			await keysChanged();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not make a key';
		} finally {
			working = false;
		}
	}

	async function allowKey() {
		working = true;
		error = null;

		try {
			await api.addSshKey(keyLabel.trim(), publicKey.trim());
			keyAllowed = true;
			await keysChanged();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not add the key';
		} finally {
			working = false;
		}
	}

	async function saveAlias() {
		error = null;
		aliasMessage = null;

		try {
			const settings = await api.getSettings();
			const isDefault = builtIn && alias.trim() === info?.defaultAlias;

			await api.saveSettings({ ...settings, sshHostAlias: isDefault ? null : alias.trim() });
			savedAlias = isDefault ? '' : alias.trim();
			aliasMessage = 'Saved. The “Open in VS Code” link will use this alias.';
			onSaved?.();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not save the alias';
		}
	}
</script>

<Modal bind:open title="Set up SSH access" size="lg">
	<div class="space-y-4">
		<div class="flex flex-wrap items-center justify-between gap-2">
			<p class="text-sm opacity-70">Which computer will you connect from?</p>

			<SegmentedControl value={os} onValueChange={onOsChange}>
				<SegmentedControl.Control>
					<SegmentedControl.Indicator />
					{#each osOptions as option (option.value)}
						<SegmentedControl.Item value={option.value} title={option.label} aria-label={option.label}>
							<SegmentedControl.ItemText>
								<span class="flex items-center gap-2">
									<option.icon class="size-4" />
									{option.label}
								</span>
							</SegmentedControl.ItemText>
							<SegmentedControl.ItemHiddenInput />
						</SegmentedControl.Item>
					{/each}
				</SegmentedControl.Control>
			</SegmentedControl>
		</div>

		{#if os === 'windows'}
			<p class="text-xs opacity-70">The Windows commands have not been tested yet. Tell us if one does not work.</p>
		{/if}

		{#if error && info === null}
			<p class="text-sm text-error-500">{error}</p>
		{:else if info === null}
			<p class="text-sm opacity-70">Loading…</p>
		{:else}
			<p class="text-xs opacity-70">
				{#if builtIn}
					DevHangar has its own SSH server, separate from this host’s. Commands run on <strong>your computer</strong>, the one you open VS Code on.
				{:else}
					The built-in SSH server is off, so VS Code connects through this host’s own SSH server. Commands run on <strong>your computer</strong>, the
					one you open VS Code on.
				{/if}
			</p>

			{#if builtIn && !info.running}
				<p class="text-sm text-warning-500">The SSH server is not running yet. {info.error ?? 'It may still be starting.'}</p>
			{/if}

			<Steps count={stepIds.length} {step} linear {isStepValid} {onStepChange}>
				<Steps.List>
					{#each stepIds as id, index (id)}
						<Steps.Item {index}>
							<Steps.Trigger>
								<Steps.Indicator>{index + 1}</Steps.Indicator>
								{stepTitles[id]}
							</Steps.Trigger>

							{#if index < stepIds.length - 1}
								<Steps.Separator />
							{/if}
						</Steps.Item>
					{/each}
				</Steps.List>

				{#each stepIds as id, index (id)}
					<Steps.Content {index}>
						{#if id === 'key'}
							<div class="space-y-3">
								<p class="text-sm">Do you already have an SSH key on this computer that you want to use?</p>

								<div class="flex flex-wrap gap-2">
									<button type="button" class="btn {choiceClass('have')}" onclick={() => chooseKey('have')}>Yes, I have one</button>
									<button type="button" class="btn {choiceClass('make')}" onclick={() => chooseKey('make')}>No, make one</button>
									{#if allowedKeys.length > 0}
										<button type="button" class="btn {choiceClass('allowed')}" onclick={() => chooseKey('allowed')}>
											Use a key that's already allowed
										</button>
									{/if}
								</div>

								{#if keyChoice === 'allowed'}
									<label class="label">
										<span class="label-text">Allowed key</span>
										<select class="select" value={selectedKeyId} onchange={onAllowedKeyChange}>
											<option value="" disabled>Pick a key</option>
											{#each allowedKeys as key (key.id)}
												<option value={key.id}>{key.label || 'unnamed key'} · {key.fingerprint}</option>
											{/each}
										</select>
									</label>

									<label class="label">
										<span class="label-text">Path to the private key on this computer</span>
										<input class="input" bind:value={keyPath} placeholder={defaultKeyPath} />
										<span class="text-xs opacity-70">
											DevHangar only has the public half, so it cannot tell where the private key is. Keys it made are usually at
											<code>{defaultKeyPath}</code>.
										</span>
									</label>

									{#if keyAllowed}
										<p class="text-sm text-success-500">This key is allowed. Press Next.</p>
									{/if}
								{:else if keyChoice === 'have'}
									<label class="label">
										<span class="label-text">Path to your private key</span>
										<input class="input" bind:value={keyPath} placeholder="~/.ssh/id_ed25519" />
										<span class="text-xs opacity-70">
											The file without <code>.pub</code>, usually in {sshDirectory(os)}. Never paste the private key anywhere.
										</span>
									</label>

									{#if builtIn}
										<p class="text-sm">DevHangar needs your <em>public</em> key. Run this and paste the line it prints:</p>
										<CodeBlock text={showPublicKeyCommand(input)} />

										<textarea class="textarea font-mono text-xs" rows="3" placeholder="ssh-ed25519 AAAA… you@computer" bind:value={publicKey} disabled={keyAllowed}
										></textarea>

										<div class="flex flex-wrap items-center gap-2">
											<input class="input w-56" placeholder="Name (for example Work laptop)" bind:value={keyLabel} disabled={keyAllowed} />
											<button type="button" class="btn preset-filled-primary-500" disabled={working || keyAllowed || publicKey.trim() === ''} onclick={allowKey}>
												Allow this key
											</button>
										</div>

										{#if keyAllowed}
											<p class="text-sm text-success-500">This key is allowed. Press Next.</p>
										{/if}
									{/if}
								{:else if builtIn}
									<p class="text-sm">
										DevHangar can make a key for this computer. The private half is downloaded once and is not kept on the server. The public half is allowed
										automatically.
									</p>

									<div class="flex flex-wrap items-center gap-2">
										<input class="input w-56" placeholder="Name (for example Work laptop)" bind:value={keyLabel} disabled={keyAllowed} />
										<button type="button" class="btn preset-filled-primary-500" disabled={working || keyAllowed} onclick={createKey}>
											Make a key and download it
										</button>
									</div>

									{#if keyAllowed}
										<p class="text-sm text-success-500">Done. The key is allowed and <code>{generatedKeyFileName}</code> is in your downloads.</p>
										<p class="text-sm">Move it into place and lock down its permissions. Change the downloads folder if your browser saves somewhere else.</p>
										<CodeBlock text={placeDownloadedKeyCommand(os)} />
									{/if}
								{:else}
									<p class="text-sm">Run this on your computer. Press Enter at the passphrase prompt to skip it, or set one for extra safety.</p>
									<CodeBlock text={generateKeyCommand(input)} />

									<label class="label">
										<span class="label-text">Key path</span>
										<input class="input" bind:value={keyPath} />
										<span class="text-xs opacity-70">The command above uses this path. Change it to use another name.</span>
									</label>
								{/if}

								{#if error}
									<p class="text-sm text-error-500">{error}</p>
								{/if}
							</div>
						{/if}

						{#if id === 'host'}
							<div class="space-y-3">
								<div class="grid gap-4 md:grid-cols-2">
									<label class="label">
										<span class="label-text">Alias</span>
										<input class="input" bind:value={alias} placeholder="devhangar" />
										<span class="text-xs opacity-70">The short name for this host. The Open in VS Code link uses it.</span>
									</label>

									<label class="label">
										<span class="label-text">Host address</span>
										<input class="input" bind:value={host} placeholder="macmini.lan" />
										<span class="text-xs opacity-70">The name or IP your computer uses to reach this host. Taken from this page’s address.</span>
									</label>

									<label class="label">
										<span class="label-text">SSH user</span>
										<input class="input" bind:value={user} readonly={builtIn} placeholder="andrew" />
										<span class="text-xs opacity-70">
											{#if builtIn}
												Fixed by DevHangar.
											{:else}
												The account on the host you log in with. It must be able to run <code>docker</code>.
											{/if}
										</span>
									</label>

									<label class="label">
										<span class="label-text">SSH port</span>
										<input class="input" bind:value={port} inputmode="numeric" />
										<span class="text-xs opacity-70">
											{#if builtIn}
												DevHangar listens on {info.port}. Change it only if you publish a different port on the host.
											{:else}
												22 unless you changed it on the host.
											{/if}
										</span>
									</label>
								</div>

								{#if hostError}
									<p class="text-sm text-error-500">{hostError}</p>
								{/if}
							</div>
						{/if}

						{#if id === 'install'}
							<div class="space-y-3">
								<p class="text-sm">
									Copy your public key to the host. This asks for the host account’s password once. If the key is already installed there, you can skip
									this step.
								</p>
								<CodeBlock text={installKeyCommand(input)} />
								<p class="text-xs opacity-70">
									No <code>ssh-copy-id</code>, or password login is turned off? Append the contents of <code>{keyPath}.pub</code> to
									<code>~/.ssh/authorized_keys</code> on the host by another route.
								</p>
							</div>
						{/if}

						{#if id === 'config'}
							<div class="space-y-3">
								<p class="text-sm">This tells SSH and VS Code how to reach the host. Add it to your SSH config:</p>
								<CodeBlock text={configBlock(input)} />

								<p class="text-sm">Or run this to append it for you:</p>
								<CodeBlock text={appendConfigCommand(input)} />

								<p class="text-xs opacity-70">
									Check first that <code>{sshDirectory(os)}config</code> does not already have a <code>Host {alias}</code> block. If it does, edit that one
									instead, because SSH uses the first match.
								</p>
							</div>
						{/if}

						{#if id === 'test'}
							<div class="space-y-3">
								<p class="text-sm">Test the connection. You should be logged in without being asked for a password:</p>
								<CodeBlock text={testConnectionCommand(input)} />

								{#if builtIn && info.hostKeyFingerprint}
									<p class="text-xs opacity-70">
										The first time, SSH asks whether to trust the host. Check that the fingerprint it shows is <code>{info.hostKeyFingerprint}</code>, then
										answer yes.
									</p>
								{/if}

								<p class="text-sm">Then check that Docker works over SSH, which VS Code needs to attach to a container:</p>
								<CodeBlock text={testDockerCommand(input)} />

								<p class="text-sm">If something goes wrong, add <code>-v</code> (<code>ssh -v {alias}</code>) and compare with this list:</p>
								<ul class="space-y-2 text-sm">
									{#each commonSshErrors as common (common.message)}
										<li>
											<code class="text-xs">{common.message}</code>
											<div class="opacity-80">{common.meaning}</div>
										</li>
									{/each}
								</ul>

								{#if aliasDiffers}
									<div class="card preset-tonal space-y-2 p-3">
										<p class="text-sm">
											DevHangar’s SSH host alias is {currentAlias === '' ? 'not set' : `“${currentAlias}”`}. Use “{alias.trim()}” so the Open in VS Code link
											matches?
										</p>
										<button type="button" class="btn btn-sm preset-filled-primary-500" onclick={saveAlias}>Save alias</button>
									</div>
								{/if}

								{#if aliasMessage}
									<p class="text-sm">{aliasMessage}</p>
								{/if}

								{#if error}
									<p class="text-sm text-error-500">{error}</p>
								{/if}
							</div>
						{/if}
					</Steps.Content>
				{/each}

				<div class="flex justify-between gap-2 pt-4">
					<Steps.PrevTrigger class="btn preset-tonal">Back</Steps.PrevTrigger>

					{#if step < stepIds.length - 1}
						<Steps.NextTrigger class="btn preset-filled-primary-500">Next</Steps.NextTrigger>
					{:else}
						<button type="button" class="btn preset-filled-primary-500" onclick={() => (open = false)}>Done</button>
					{/if}
				</div>
			</Steps>
		{/if}
	</div>
</Modal>
