<script lang="ts">
	import Apple from '@lucide/svelte/icons/apple';
	import Monitor from '@lucide/svelte/icons/monitor';
	import Terminal from '@lucide/svelte/icons/terminal';
	import { SegmentedControl, Steps } from '@skeletonlabs/skeleton-svelte';
	import CodeBlock from './CodeBlock.svelte';
	import Modal from './Modal.svelte';
	import type { Component } from 'svelte';
	import { api } from '$lib/api';
	import {
		appendConfigCommand,
		commonSshErrors,
		configBlock,
		defaultKeyPath,
		generateKeyCommand,
		installKeyCommand,
		sshDirectory,
		testConnectionCommand,
		testDockerCommand,
		validateHostDetails,
		type ClientOs,
		type SshSetupInput
	} from '$lib/ssh-setup';

	let { open = $bindable(false), onSaved }: { open: boolean; onSaved?: () => void } = $props();

	const stepTitles = ['Your key', 'Host details', 'Install the key', 'SSH config', 'Test it'];
	const osOptions: { value: ClientOs; label: string; icon: Component<{ class?: string }> }[] = [
		{ value: 'linux', label: 'Linux', icon: Terminal },
		{ value: 'macos', label: 'macOS', icon: Apple },
		{ value: 'windows', label: 'Windows', icon: Monitor }
	];

	let step = $state(0);
	let os = $state<ClientOs>(detectOs());
	let hasKey = $state(false);
	let keyPath = $state(defaultKeyPath);
	let alias = $state('');
	let host = $state('');
	let user = $state('');
	let port = $state('22');
	let savedAlias = $state('');
	let aliasMessage = $state<string | null>(null);
	let error = $state<string | null>(null);

	const input = $derived<SshSetupInput>({ os, keyPath, alias, host, user, port });
	const hostError = $derived(validateHostDetails(input));
	const keyPathMissing = $derived(keyPath.trim() === '');
	const aliasDiffers = $derived(alias.trim() !== '' && alias.trim() !== savedAlias);

	$effect(() => {
		if (open) {
			start();
		}
	});

	function detectOs(): ClientOs {
		const platform = navigator.userAgent.toLowerCase();

		if (platform.includes('windows')) {
			return 'windows';
		}

		if (platform.includes('mac')) {
			return 'macos';
		}

		return 'linux';
	}

	async function start() {
		step = 0;
		error = null;
		aliasMessage = null;
		host = host || window.location.hostname;

		try {
			const settings = await api.getSettings();
			savedAlias = settings.sshHostAlias ?? '';
			alias = alias || savedAlias;
		} catch {
			savedAlias = '';
		}
	}

	function isStepValid(index: number): boolean {
		if (index === 0) {
			return !keyPathMissing;
		}

		if (index === 1) {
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

	function chooseKey(existing: boolean) {
		hasKey = existing;

		if (!existing) {
			keyPath = defaultKeyPath;
		}
	}

	async function saveAlias() {
		error = null;
		aliasMessage = null;

		try {
			const settings = await api.getSettings();
			await api.saveSettings({ ...settings, sshHostAlias: alias.trim() });
			savedAlias = alias.trim();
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

		<p class="text-xs opacity-70">
			Everything here runs on <strong>your computer</strong>, the one you open VS Code on, unless a step says otherwise. DevHangar never sees your private key.
		</p>

		<Steps count={stepTitles.length} {step} linear {isStepValid} {onStepChange}>
			<Steps.List>
				{#each stepTitles as title, index (title)}
					<Steps.Item {index}>
						<Steps.Trigger>
							<Steps.Indicator>{index + 1}</Steps.Indicator>
							{title}
						</Steps.Trigger>

						{#if index < stepTitles.length - 1}
							<Steps.Separator />
						{/if}
					</Steps.Item>
				{/each}
			</Steps.List>

			<Steps.Content index={0}>
				<div class="space-y-3">
					<p class="text-sm">Do you already have an SSH key you want to use for this host?</p>

					<div class="flex gap-2">
						<button type="button" class="btn {hasKey ? 'preset-filled-primary-500' : 'preset-tonal'}" onclick={() => chooseKey(true)}>Yes, I have one</button>
						<button type="button" class="btn {hasKey ? 'preset-tonal' : 'preset-filled-primary-500'}" onclick={() => chooseKey(false)}>No, create one</button>
					</div>

					{#if hasKey}
						<label class="label">
							<span class="label-text">Path to your private key</span>
							<input class="input" bind:value={keyPath} placeholder="~/.ssh/id_ed25519" />
							<span class="text-xs opacity-70">
								The file without <code>.pub</code>, usually in {sshDirectory(os)}. Reusing a key is fine. Never paste the private key anywhere.
							</span>
						</label>
					{:else}
						<p class="text-sm">Run this on your computer. Press Enter when asked for a passphrase to skip it, or set one for extra safety.</p>
						<CodeBlock text={generateKeyCommand(input)} />

						<label class="label">
							<span class="label-text">Key path</span>
							<input class="input" bind:value={keyPath} />
							<span class="text-xs opacity-70">The command above uses this path. Change it to use another name.</span>
						</label>
					{/if}
				</div>
			</Steps.Content>

			<Steps.Content index={1}>
				<div class="grid gap-4 md:grid-cols-2">
					<label class="label">
						<span class="label-text">Alias</span>
						<input class="input" bind:value={alias} placeholder="macmini" />
						<span class="text-xs opacity-70">The short name for this host. It goes in DevHangar’s settings too.</span>
					</label>

					<label class="label">
						<span class="label-text">Host address</span>
						<input class="input" bind:value={host} placeholder="macmini.lan" />
						<span class="text-xs opacity-70">The name or IP your computer uses to reach the host. Taken from this page’s address.</span>
					</label>

					<label class="label">
						<span class="label-text">SSH user</span>
						<input class="input" bind:value={user} placeholder="andrew" />
						<span class="text-xs opacity-70">The account on the host you log in with. It must be able to run <code>docker</code>.</span>
					</label>

					<label class="label">
						<span class="label-text">SSH port</span>
						<input class="input" bind:value={port} inputmode="numeric" />
						<span class="text-xs opacity-70">22 unless you changed it on the host.</span>
					</label>
				</div>

				{#if hostError}
					<p class="text-sm text-error-500">{hostError}</p>
				{/if}
			</Steps.Content>

			<Steps.Content index={2}>
				<div class="space-y-3">
					<p class="text-sm">
						Copy your public key to the host. This asks for the host account’s password once. If the key is already installed there, you can skip this step.
					</p>
					<CodeBlock text={installKeyCommand(input)} />
					<p class="text-xs opacity-70">
						No <code>ssh-copy-id</code>, or password login is turned off? Append the contents of <code>{keyPath}.pub</code> to
						<code>~/.ssh/authorized_keys</code> on the host by another route.
					</p>
				</div>
			</Steps.Content>

			<Steps.Content index={3}>
				<div class="space-y-3">
					<p class="text-sm">This tells SSH and VS Code how to reach the host. Add it to your SSH config:</p>
					<CodeBlock text={configBlock(input)} />

					<p class="text-sm">Or run this to append it for you:</p>
					<CodeBlock text={appendConfigCommand(input)} />

					<p class="text-xs opacity-70">
						Check first that <code>{sshDirectory(os)}config</code> does not already have a <code>Host {alias}</code> block. If it does, edit that one instead, because SSH
						uses the first match.
					</p>
				</div>
			</Steps.Content>

			<Steps.Content index={4}>
				<div class="space-y-3">
					<p class="text-sm">Test the connection. You should be logged in without being asked for a password:</p>
					<CodeBlock text={testConnectionCommand(input)} />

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
							<p class="text-sm">DevHangar’s SSH host alias is {savedAlias === '' ? 'not set' : `“${savedAlias}”`}. Use “{alias.trim()}” so the Open in VS Code link matches?</p>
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
			</Steps.Content>

			<div class="flex justify-between gap-2 pt-4">
				<Steps.PrevTrigger class="btn preset-tonal">Back</Steps.PrevTrigger>

				{#if step < stepTitles.length - 1}
					<Steps.NextTrigger class="btn preset-filled-primary-500">Next</Steps.NextTrigger>
				{:else}
					<button type="button" class="btn preset-filled-primary-500" onclick={() => (open = false)}>Done</button>
				{/if}
			</div>
		</Steps>
	</div>
</Modal>
