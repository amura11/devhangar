import { HttpTransportType, HubConnectionBuilder, HubConnectionState, type HubConnection, type RetryContext } from '@microsoft/signalr';
import { nextRetryDelay } from './retry-delay';

export interface EventHandlers {
	onStatusChanged?: (workspaceId: string, status: string, message: string | null) => void;
	onWorkspaceDeleted?: (workspaceId: string) => void;
	onOperationLog?: (operationId: string, line: string, stream: string) => void;
	onStats?: (workspaceId: string, cpuPercent: number, memoryBytes: number, memoryLimitBytes: number) => void;
	onOperationFinished?: (operationId: string, state: string) => void;
	/** Fires after each successful connection, once subscriptions are in place. Events missed while disconnected are gone, so reload what you show. */
	onConnected?: (reconnected: boolean) => void;
}

export interface EventConnection {
	/** Resolves once the server has the subscription, or at once when the hub is not connected. It never rejects and never waits long. */
	subscribeOperation: (operationId: string) => Promise<void>;
	subscribeStats: (workspaceId: string) => void;
	unsubscribeStats: (workspaceId: string) => void;
	close: () => Promise<void>;
}

const subscribeWaitMilliseconds = 3000;

export function connectEvents(handlers: EventHandlers): EventConnection {
	const operations = new Set<string>();
	const stats = new Set<string>();
	let closed = false;
	let hasConnected = false;

	const connection: HubConnection = new HubConnectionBuilder()
		.withUrl('/hubs/events', { transport: HttpTransportType.WebSockets, skipNegotiation: true })
		.withAutomaticReconnect({ nextRetryDelayInMilliseconds: (context: RetryContext) => nextRetryDelay(context.previousRetryCount) })
		.build();

	connection.on('WorkspaceStatusChanged', (id, status, message) => handlers.onStatusChanged?.(id, status, message));
	connection.on('WorkspaceDeleted', (id) => handlers.onWorkspaceDeleted?.(id));
	connection.on('OperationLog', (id, line, stream) => handlers.onOperationLog?.(id, line, stream));
	connection.on('OperationFinished', (id, state) => handlers.onOperationFinished?.(id, state));
	connection.on('Stats', (id, cpu, memory, limit) => handlers.onStats?.(id, cpu, memory, limit));

	connection.onreconnected(() => {
		replaySubscriptions();
		handlers.onConnected?.(true);
	});

	// Groups belong to a connection id, so a new connection starts with none and the old subscriptions must be sent again.
	function replaySubscriptions() {
		for (const id of operations) {
			invokeIfConnected('SubscribeOperation', id);
		}

		for (const id of stats) {
			invokeIfConnected('SubscribeStats', id);
		}
	}

	async function invokeIfConnected(method: string, argument: string): Promise<void> {
		if (connection.state !== HubConnectionState.Connected) {
			return;
		}

		try {
			await connection.invoke(method, argument);
		} catch (e) {
			console.warn(`Live updates: ${method} failed`, e);
		}
	}

	async function startUntilConnected() {
		let attempt = 0;

		while (!closed) {
			try {
				await connection.start();
				replaySubscriptions();
				handlers.onConnected?.(hasConnected);
				hasConnected = true;

				return;
			} catch (e) {
				if (closed) {
					return;
				}

				console.warn('Live updates unavailable, will retry', e);
				await wait(nextRetryDelay(attempt));
				attempt += 1;
			}
		}
	}

	// Live updates are an enhancement: the page never waits for the hub.
	startUntilConnected();

	return {
		subscribeOperation: (operationId) => {
			operations.add(operationId);

			return Promise.race([invokeIfConnected('SubscribeOperation', operationId), wait(subscribeWaitMilliseconds)]);
		},
		subscribeStats: (workspaceId) => {
			stats.add(workspaceId);
			invokeIfConnected('SubscribeStats', workspaceId);
		},
		unsubscribeStats: (workspaceId) => {
			stats.delete(workspaceId);
			invokeIfConnected('UnsubscribeStats', workspaceId);
		},
		close: () => {
			closed = true;

			return connection.stop();
		}
	};
}

function wait(milliseconds: number): Promise<void> {
	return new Promise((resolve) => setTimeout(resolve, milliseconds));
}
