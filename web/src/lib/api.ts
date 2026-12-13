import type {
	AppSettings,
	ConnectInfo,
	CreateWorkspaceRequest,
	Operation,
	SystemStatus,
	Workspace,
	WorkspaceAction
} from './types';

export class ApiError extends Error {
	status: number;

	constructor(status: number, message: string) {
		super(message);
		this.status = status;
	}
}

async function readErrorMessage(response: Response): Promise<string> {
	try {
		const body = await response.json();
		return body.error ?? response.statusText;
	} catch {
		return response.statusText;
	}
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
	const headers: Record<string, string> = {};

	if (init?.body) {
		headers['content-type'] = 'application/json';
	}

	const response = await fetch(path, { ...init, headers });

	if (!response.ok) {
		throw new ApiError(response.status, await readErrorMessage(response));
	}

	const isText = response.headers.get('content-type')?.startsWith('text/plain');

	if (isText) {
		return (await response.text()) as T;
	}

	return (await response.json()) as T;
}

export const api = {
	listWorkspaces: () => request<Workspace[]>('/api/workspaces'),

	getWorkspace: (slug: string) => request<Workspace>(`/api/workspaces/${slug}`),

	createWorkspace: (body: CreateWorkspaceRequest) =>
		request<{ workspace: Workspace; operationId: string }>('/api/workspaces', {
			method: 'POST',
			body: JSON.stringify(body)
		}),

	runAction: (slug: string, action: WorkspaceAction) =>
		request<{ operationId: string }>(`/api/workspaces/${slug}/${action}`, { method: 'POST' }),

	deleteWorkspace: (slug: string, keepFiles: boolean) =>
		request<{ operationId: string }>(`/api/workspaces/${slug}?keepFiles=${keepFiles}`, {
			method: 'DELETE'
		}),

	getConnectInfo: (slug: string) => request<ConnectInfo>(`/api/workspaces/${slug}/connect`),

	listOperations: (workspaceId: string) =>
		request<Operation[]>(`/api/operations?workspaceId=${workspaceId}`),

	getOperationLog: (operationId: string) => request<string>(`/api/operations/${operationId}/log`),

	cancelOperation: (operationId: string) =>
		request<void>(`/api/operations/${operationId}/cancel`, { method: 'POST' }),

	getSettings: () => request<AppSettings>('/api/settings'),

	saveSettings: (settings: AppSettings) =>
		request<AppSettings>('/api/settings', { method: 'PUT', body: JSON.stringify(settings) }),

	getSystem: () => request<SystemStatus>('/api/system')
};
