import { HubConnectionBuilder, type HubConnection } from '@microsoft/signalr';

export interface EventHandlers {
	onStatusChanged?: (workspaceId: string, status: string, message: string | null) => void;
	onWorkspaceDeleted?: (workspaceId: string) => void;
	onOperationLog?: (operationId: string, line: string, stream: string) => void;
	onOperationFinished?: (operationId: string, state: string) => void;
}

export interface EventConnection {
	subscribeOperation: (operationId: string) => Promise<void>;
	close: () => Promise<void>;
}

export async function connectEvents(handlers: EventHandlers): Promise<EventConnection> {
	const connection: HubConnection = new HubConnectionBuilder()
		.withUrl('/hubs/events')
		.withAutomaticReconnect()
		.build();

	connection.on('WorkspaceStatusChanged', (id, status, message) =>
		handlers.onStatusChanged?.(id, status, message)
	);
	connection.on('WorkspaceDeleted', (id) => handlers.onWorkspaceDeleted?.(id));
	connection.on('OperationLog', (id, line, stream) => handlers.onOperationLog?.(id, line, stream));
	connection.on('OperationFinished', (id, state) => handlers.onOperationFinished?.(id, state));

	await connection.start();

	return {
		subscribeOperation: (operationId) => connection.invoke('SubscribeOperation', operationId),
		close: () => connection.stop()
	};
}
