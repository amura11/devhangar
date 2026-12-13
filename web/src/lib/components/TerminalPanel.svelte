<script lang="ts">
	import TerminalIcon from '@lucide/svelte/icons/terminal';
	import X from '@lucide/svelte/icons/x';
	import IconButton from '$lib/components/IconButton.svelte';
	import { HubConnectionBuilder, type HubConnection } from '@microsoft/signalr';
	import { FitAddon } from '@xterm/addon-fit';
	import { Terminal } from '@xterm/xterm';
	import '@xterm/xterm/css/xterm.css';

	let { slug }: { slug: string } = $props();

	let container: HTMLDivElement;
	let phase = $state<'idle' | 'open' | 'closed'>('idle');
	let error = $state<string | null>(null);
	let terminal: Terminal | null = null;
	let connection: HubConnection | null = null;
	let fit: FitAddon | null = null;

	async function open() {
		error = null;
		terminal = new Terminal({ cursorBlink: true, fontSize: 13 });
		fit = new FitAddon();
		terminal.loadAddon(fit);
		terminal.open(container);
		fit.fit();

		connection = new HubConnectionBuilder().withUrl('/hubs/terminal').build();
		connection.on('Output', (text: string) => terminal?.write(text));
		connection.on('Exited', () => {
			phase = 'closed';
			terminal?.write('\r\n[session ended]\r\n');
		});

		terminal.onData((data) => connection?.invoke('Input', data));
		terminal.onResize(({ cols, rows }) => connection?.invoke('Resize', cols, rows));

		try {
			await connection.start();
			await connection.invoke('Open', slug, terminal.cols, terminal.rows);
			phase = 'open';
			terminal.focus();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not open a terminal';
			close();
		}
	}

	function close() {
		connection?.stop();
		connection = null;
		terminal?.dispose();
		terminal = null;
		phase = 'idle';
	}

	function onWindowResize() {
		fit?.fit();
	}

	$effect(() => {
		return () => close();
	});
</script>

<svelte:window onresize={onWindowResize} />

<section class="space-y-3">
	<div class="flex items-center justify-between">
		<h2 class="h5">Terminal</h2>
		{#if phase === 'open'}
			<IconButton icon={X} label="Close terminal" small onclick={close} />
		{:else}
			<button class="btn btn-sm preset-filled-primary-500" onclick={open}><TerminalIcon class="size-4" />Open terminal</button>
		{/if}
	</div>
	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}
	<div class="rounded-container bg-black p-2" class:hidden={phase === 'idle'}>
		<div bind:this={container} class="h-96 overflow-hidden"></div>
	</div>
</section>
