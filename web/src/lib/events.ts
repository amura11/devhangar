import { HttpTransportType, HubConnectionBuilder, type HubConnection } from '@microsoft/signalr';

export interface EventHandlers {
	onStatusChanged?: (workspaceId: string, status: string, message: string | null) => void;
	onWorkspaceDeleted?: (workspaceId: string) => void;
	onOperationLog?: (operationId: string, line: string, stream: string) => void;
	onStats?: (workspaceId: string, cpuPercent: number, memoryBytes: number, memoryLimitBytes: number) => void;
	onOperationFinished?: (operationId: string, state: string) => void;
}

export interface EventConnection {
	subscribeOperation: (operationId: string) => Promise<void>;
	subscribeStats: (workspaceId: string) => Promise<void>;
	unsubscribeStats: (workspaceId: string) => Promise<void>;
	close: () => Promise<void>;
}

export function connectEvents(handlers: EventHandlers): EventConnection {
	const connection: HubConnection = new HubConnectionBuilder()
		.withUrl('/hubs/events', { transport: HttpTransportType.WebSockets, skipNegotiation: true })
		.withAutomaticReconnect()
		.build();

	connection.on('WorkspaceStatusChanged', (id, status, message) =>
		handlers.onStatusChanged?.(id, status, message)
	);
	connection.on('WorkspaceDeleted', (id) => handlers.onWorkspaceDeleted?.(id));
	connection.on('OperationLog', (id, line, stream) => handlers.onOperationLog?.(id, line, stream));
	connection.on('OperationFinished', (id, state) => handlers.onOperationFinished?.(id, state));

	connection.on('Stats', (id, cpu, memory, limit) => handlers.onStats?.(id, cpu, memory, limit));

	// Live updates are an enhancement: never make the page wait for, or fail on, the hub.
	const started = connection.start().then(
		() => true,
		(e) => {
			console.warn('Live updates unavailable', e);
			return false;
		}
	);

	async function invoke(method: string, argument: string) {
		if (await started) {
			await connection.invoke(method, argument);
		}
	}

	return {
		subscribeOperation: (operationId) => invoke('SubscribeOperation', operationId),
		subscribeStats: (workspaceId) => invoke('SubscribeStats', workspaceId),
		unsubscribeStats: (workspaceId) => invoke('UnsubscribeStats', workspaceId),
		close: () => connection.stop()
	};
}
