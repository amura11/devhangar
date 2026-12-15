<script lang="ts">
	import CircleArrowUp from '@lucide/svelte/icons/circle-arrow-up';
	import RefreshCw from '@lucide/svelte/icons/refresh-cw';
	import Save from '@lucide/svelte/icons/save';
	import { api } from '$lib/api';
	import Modal from '$lib/components/Modal.svelte';
	import type { UpdateSettings, UpdateStatus } from '$lib/types';

	const pollMilliseconds = 3000;
	const giveUpAfterMilliseconds = 5 * 60 * 1000;

	let status = $state<UpdateStatus | null>(null);
	let settings = $state<UpdateSettings | null>(null);
	let confirming = $state(false);
	let checking = $state(false);
	let updating = $state(false);
	let message = $state<string | null>(null);
	let error = $state<string | null>(null);

	const available = $derived(status?.lastCheck?.updateAvailable === true);
	const busy = $derived(updating || (status?.inProgress ?? false));

	async function load() {
		status = await api.getUpdateStatus();
		settings = await api.getUpdateSettings();
	}

	async function check() {
		checking = true;
		error = null;

		try {
			status = await api.checkForUpdate();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not check';
		} finally {
			checking = false;
		}
	}

	async function saveSettings(event: SubmitEvent) {
		event.preventDefault();
		error = null;
		message = null;

		if (!settings) {
			return;
		}

		try {
			settings = await api.saveUpdateSettings(settings);
			message = 'Saved';
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not save';
		}
	}

	async function startUpdate() {
		confirming = false;
		error = null;
		message = null;

		const previous = status?.lastUpdate?.finishedAt ?? null;

		try {
			await api.startUpdate();
		} catch (e) {
			error = e instanceof Error ? e.message : 'Could not start the update';
			return;
		}

		updating = true;
		message = 'Updating. DevHangar will be unavailable for a moment.';
		await waitForResult(previous);
	}

	/** The server goes away while it is replaced, so failed requests are expected here. */
	async function waitForResult(previousFinishedAt: string | null) {
		const deadline = Date.now() + giveUpAfterMilliseconds;

		while (Date.now() < deadline) {
			await new Promise((resolve) => setTimeout(resolve, pollMilliseconds));

			try {
				const latest = await api.getUpdateStatus();
				const finished = latest.lastUpdate && latest.lastUpdate.finishedAt !== previousFinishedAt;

				if (!latest.inProgress && finished) {
					status = latest;
					updating = false;
					announce(latest);

					return;
				}
			} catch {
				// Still restarting.
			}
		}

		updating = false;
		error = 'The update is taking longer than expected. Reload the page in a minute.';
	}

	function announce(latest: UpdateStatus) {
		const outcome = latest.lastUpdate;

		if (outcome?.state === 'Succeeded') {
			message = 'Updated. Reloading…';
			setTimeout(() => location.reload(), 1500);

			return;
		}

		if (outcome?.state === 'RolledBack' || outcome?.state === 'Failed') {
			error = outcome.message;
			message = null;

			return;
		}

		message = outcome?.message ?? null;
	}

	function digestLabel(digest: string | null): string {
		return digest ? digest.replace('sha256:', '').slice(0, 12) : '';
	}

	$effect(() => {
		load().catch((e) => (error = e instanceof Error ? e.message : 'Could not load update status'));
	});
</script>

<section id="updates" class="card preset-filled-surface-100-900 space-y-4 p-6">
	<h2 class="h5">Updates</h2>

	{#if status}
		<dl class="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-sm">
			<dt class="opacity-70">Version</dt>
			<dd>{status.version}</dd>
			<dt class="opacity-70">Image</dt>
			<dd class="break-all">{status.image ?? 'unknown'}</dd>
			<dt class="opacity-70">Status</dt>
			<dd>
				{#if busy}
					Updating…
				{:else if status.lastCheck === null}
					Not checked yet
				{:else if status.lastCheck.error}
					<span class="text-warning-500">{status.lastCheck.error}</span>
				{:else if available}
					<span class="text-success-500">New version available ({digestLabel(status.lastCheck.latestDigest)})</span>
				{:else}
					Up to date
				{/if}
			</dd>
			{#if status.lastCheck}
				<dt class="opacity-70">Last checked</dt>
				<dd>{new Date(status.lastCheck.checkedAt).toLocaleString()}</dd>
			{/if}
		</dl>

		{#if !status.canSelfUpdate}
			<p class="text-xs text-warning-500">{status.reason}</p>
		{/if}

		{#if status.lastUpdate}
			<p class="text-xs opacity-80">
				Last update: <strong>{status.lastUpdate.state}</strong> · {new Date(status.lastUpdate.finishedAt).toLocaleString()}
				<span class="block">{status.lastUpdate.message}</span>
			</p>
		{/if}

		<div class="flex flex-wrap gap-2">
			<button class="btn btn-sm preset-tonal" onclick={check} disabled={checking || busy}>
				<RefreshCw class="size-4" />{checking ? 'Checking…' : 'Check now'}
			</button>
			<button
				class="btn btn-sm preset-filled-primary-500"
				onclick={() => (confirming = true)}
				disabled={busy || !status.canSelfUpdate || !available}
			>
				<CircleArrowUp class="size-4" />Update now
			</button>
		</div>
	{/if}

	{#if settings}
		<form class="space-y-3 border-t border-surface-300-700 pt-4" onsubmit={saveSettings}>
			<label class="flex items-center gap-2 text-sm">
				<input type="checkbox" class="checkbox" bind:checked={settings.checkEnabled} />
				Check for updates and tell me
			</label>
			<label class="flex items-center gap-2 text-sm">
				<input type="checkbox" class="checkbox" bind:checked={settings.autoUpdateEnabled} disabled={!settings.checkEnabled || !status?.canSelfUpdate} />
				Install updates automatically
			</label>
			{#if settings.autoUpdateEnabled}
				<div class="flex items-center gap-2 text-sm">
					<span>Only between</span>
					<input class="input w-20" type="number" min="0" max="23" bind:value={settings.windowStartHour} />
					<span>and</span>
					<input class="input w-20" type="number" min="0" max="23" bind:value={settings.windowEndHour} />
					<span class="opacity-70">o'clock</span>
				</div>
				<p class="text-xs opacity-70">
					Uses the container's time zone (set <code>TZ</code> on the container). Waits while a workspace operation runs and
					tries each new version once, so a version that is rolled back is not retried.
				</p>
			{/if}
			<button class="btn btn-sm preset-tonal" type="submit"><Save class="size-4" />Save</button>
		</form>
	{/if}

	{#if message}
		<p class="text-sm text-success-500">{message}</p>
	{/if}
	{#if error}
		<p class="text-sm text-error-500">{error}</p>
	{/if}
</section>

<Modal bind:open={confirming} title="Update DevHangar?">
	<div class="space-y-4 text-sm">
		<p>
			DevHangar will back up its database, pull the new image and restart. Your workspaces keep running. If the new version does
			not start properly, the old one is put back automatically.
		</p>
		<div class="flex gap-2">
			<button class="btn preset-filled-primary-500" onclick={startUpdate}><CircleArrowUp class="size-4" />Update</button>
			<button class="btn preset-tonal" onclick={() => (confirming = false)}>Cancel</button>
		</div>
	</div>
</Modal>
