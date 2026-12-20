import type {
	AppSettings,
	AuthStatus,
	AuthorizedKey,
	GeneratedClientKey,
	SshServerInfo,
	CatalogItem,
	ComposeService,
	DiskUsageEntry,
	EffectiveEnvVar,
	EnvVar,
	PortView,
	UpdateSettings,
	UpdateStatus,
	UpdateWorkspaceOptionsRequest,
	CreateCredentialRequest,
	Credential,
	GitStatus,
	HostKeyCheck,
	SystemCheck,
	ConfigCommit,
	ConfigVersion,
	ConnectInfo,
	CreateWorkspaceRequest,
	Operation,
	SaveTemplateRequest,
	SetConfigSourceRequest,
	SystemStatus,
	Template,
	Workspace,
	WorkspaceAction,
	WorkspaceConfig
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

	if (response.status === 401 && !path.startsWith('/api/auth')) {
		location.assign('/login');
	}

	if (!response.ok) {
		throw new ApiError(response.status, await readErrorMessage(response));
	}

	const isText = response.headers.get('content-type')?.startsWith('text/plain');

	if (isText) {
		return (await response.text()) as T;
	}

	const body = await response.text();

	if (body === '') {
		return undefined as T;
	}

	return JSON.parse(body) as T;
}

export const api = {
	getSshInfo: () => request<SshServerInfo>('/api/ssh/'),

	addSshKey: (label: string, publicKey: string) =>
		request<AuthorizedKey>('/api/ssh/keys', { method: 'POST', body: JSON.stringify({ label, publicKey }) }),

	generateSshKey: (label: string) =>
		request<GeneratedClientKey>('/api/ssh/keys/generate', { method: 'POST', body: JSON.stringify({ label }) }),

	removeSshKey: (id: string) => request<void>(`/api/ssh/keys/${id}`, { method: 'DELETE' }),

	getAuthStatus: () => request<AuthStatus>('/api/auth/'),

	setUpPassword: (setupToken: string, password: string) =>
		request<void>('/api/auth/setup', { method: 'POST', body: JSON.stringify({ setupToken, password }) }),

	logIn: (password: string) =>
		request<void>('/api/auth/login', { method: 'POST', body: JSON.stringify({ password }) }),

	logOut: () => request<void>('/api/auth/logout', { method: 'POST' }),

	listWorkspaces: () => request<Workspace[]>('/api/workspaces'),

	getWorkspace: (slug: string) => request<Workspace>(`/api/workspaces/${slug}`),

	createWorkspace: (body: CreateWorkspaceRequest) =>
		request<{ workspace: Workspace; operationId: string }>('/api/workspaces', {
			method: 'POST',
			body: JSON.stringify(body)
		}),

	runAction: (slug: string, action: WorkspaceAction) => {
		const path = action === 'rebuild-no-cache' ? 'rebuild?noCache=true' : action;

		return request<{ operationId: string }>(`/api/workspaces/${slug}/${path}`, { method: 'POST' });
	},

	updateWorkspaceOptions: (slug: string, body: UpdateWorkspaceOptionsRequest) =>
		request<Workspace>(`/api/workspaces/${slug}`, { method: 'PATCH', body: JSON.stringify(body) }),

	duplicateWorkspace: (slug: string, name: string | null, repoFolder: string | null) =>
		request<{ workspace: Workspace; operationId: string }>(`/api/workspaces/${slug}/duplicate`, {
			method: 'POST',
			body: JSON.stringify({ name, repoFolder })
		}),

	renameRepoFolder: (slug: string, repoFolder: string) =>
		request<{ operationId: string }>(`/api/workspaces/${slug}/repo-folder`, {
			method: 'POST',
			body: JSON.stringify({ repoFolder })
		}),

	getPorts: (slug: string) => request<PortView[]>(`/api/workspaces/${slug}/ports`),

	listEnv: (slug?: string) => request<EnvVar[]>(slug ? `/api/workspaces/${slug}/env` : '/api/env'),

	createEnv: (body: { name: string; value: string; isSecret: boolean }, slug?: string) =>
		request<EnvVar>(slug ? `/api/workspaces/${slug}/env` : '/api/env', {
			method: 'POST',
			body: JSON.stringify(body)
		}),

	updateEnv: (id: string, body: { value: string | null; isSecret: boolean }) =>
		request<EnvVar>(`/api/env/${id}`, { method: 'PUT', body: JSON.stringify(body) }),

	deleteEnv: (id: string) => request<void>(`/api/env/${id}`, { method: 'DELETE' }),

	getEffectiveEnv: (slug: string) => request<EffectiveEnvVar[]>(`/api/workspaces/${slug}/env/effective`),

	applyEnv: (slug: string) => request<void>(`/api/workspaces/${slug}/env/apply`, { method: 'POST' }),

	getUpdateStatus: () => request<UpdateStatus>('/api/update'),

	checkForUpdate: () => request<UpdateStatus>('/api/update/check', { method: 'POST' }),

	startUpdate: () => request<void>('/api/update/start', { method: 'POST' }),

	getUpdateSettings: () => request<UpdateSettings>('/api/update/settings'),

	saveUpdateSettings: (settings: UpdateSettings) =>
		request<UpdateSettings>('/api/update/settings', { method: 'PUT', body: JSON.stringify(settings) }),

	getServices: (slug: string) => request<ComposeService[]>(`/api/workspaces/${slug}/services`),

	listFeatures: () => request<CatalogItem[]>('/api/catalog/features'),

	listOfficialTemplates: () => request<CatalogItem[]>('/api/catalog/templates'),

	importOfficialTemplate: (id: string, optionsJson: string | null) =>
		request<Template>('/api/catalog/templates/import', {
			method: 'POST',
			body: JSON.stringify({ id, optionsJson })
		}),

	getDiskUsage: () => request<DiskUsageEntry[]>('/api/disk'),

	prune: (target: 'BuildCache' | 'DanglingImages') =>
		request<{ summary: string }>('/api/disk/prune', { method: 'POST', body: JSON.stringify({ target }) }),

	pushConfigStore: () => request<void>('/api/config-store/push', { method: 'POST' }),

	getGitStatus: (slug: string, refresh = false) =>
		request<GitStatus>(`/api/workspaces/${slug}/git?refresh=${refresh}`),

	listCredentials: () => request<Credential[]>('/api/credentials'),

	createCredential: (body: CreateCredentialRequest) =>
		request<Credential>('/api/credentials', { method: 'POST', body: JSON.stringify(body) }),

	deleteCredential: (id: string) => request<void>(`/api/credentials/${id}`, { method: 'DELETE' }),

	checkHostKey: (repoUrl: string) =>
		request<HostKeyCheck>('/api/host-keys/check', { method: 'POST', body: JSON.stringify({ repoUrl }) }),

	trustHostKey: (repoUrl: string, fingerprints: string[]) =>
		request<void>('/api/host-keys/trust', {
			method: 'POST',
			body: JSON.stringify({ repoUrl, fingerprints })
		}),

	runSystemChecks: () => request<SystemCheck[]>('/api/system/checks'),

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

	getSystem: () => request<SystemStatus>('/api/system'),

	getWorkspaceConfig: (slug: string) => request<WorkspaceConfig>(`/api/workspaces/${slug}/config`),

	saveWorkspaceConfig: (slug: string, content: string) =>
		request<void>(`/api/workspaces/${slug}/config`, {
			method: 'PUT',
			body: JSON.stringify({ content })
		}),

	setConfigSource: (slug: string, body: SetConfigSourceRequest) =>
		request<void>(`/api/workspaces/${slug}/config/source`, {
			method: 'PUT',
			body: JSON.stringify(body)
		}),

	setMaterialize: (slug: string, materialize: boolean) =>
		request<void>(`/api/workspaces/${slug}/config/materialize`, {
			method: 'PUT',
			body: JSON.stringify({ materialize })
		}),

	getWorkspaceConfigHistory: (slug: string) =>
		request<ConfigCommit[]>(`/api/workspaces/${slug}/config/history`),

	getWorkspaceConfigVersion: (slug: string, sha: string) =>
		request<ConfigVersion>(`/api/workspaces/${slug}/config/history/${sha}`),

	restoreWorkspaceConfig: (slug: string, sha: string) =>
		request<void>(`/api/workspaces/${slug}/config/history/${sha}/restore`, { method: 'POST' }),

	listTemplates: () => request<Template[]>('/api/templates'),

	getTemplate: (id: string) => request<Template>(`/api/templates/${id}`),

	createTemplate: (body: SaveTemplateRequest) =>
		request<Template>('/api/templates', { method: 'POST', body: JSON.stringify(body) }),

	updateTemplate: (id: string, body: SaveTemplateRequest) =>
		request<Template>(`/api/templates/${id}`, { method: 'PUT', body: JSON.stringify(body) }),

	deleteTemplate: (id: string) => request<void>(`/api/templates/${id}`, { method: 'DELETE' }),

	getTemplateHistory: (id: string) => request<ConfigCommit[]>(`/api/templates/${id}/history`),

	getTemplateVersion: (id: string, sha: string) =>
		request<ConfigVersion>(`/api/templates/${id}/history/${sha}`),

	restoreTemplate: (id: string, sha: string) =>
		request<void>(`/api/templates/${id}/history/${sha}/restore`, { method: 'POST' })
};
