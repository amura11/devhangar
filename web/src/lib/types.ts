export type WorkspaceStatus =
	| 'Creating'
	| 'Cloning'
	| 'Building'
	| 'Running'
	| 'Stopped'
	| 'Error'
	| 'Deleting';

export type OperationState = 'Queued' | 'Running' | 'Succeeded' | 'Failed' | 'Cancelled';

export interface Workspace {
	id: string;
	slug: string;
	displayName: string;
	repoUrl: string;
	branch: string | null;
	status: WorkspaceStatus;
	statusMessage: string | null;
	containerName: string | null;
	createdAt: string;
	lastStartedAt: string | null;
	lastOperationId: string | null;
}

export interface Operation {
	id: string;
	workspaceId: string;
	kind: string;
	state: OperationState;
	queuedAt: string;
	startedAt: string | null;
	finishedAt: string | null;
	summary: string | null;
}

export interface ConnectInfo {
	vscodeUri: string | null;
	cliCommand: string | null;
	manualSteps: string[];
	warning: string | null;
}

export interface AppSettings {
	sshHostAlias: string | null;
}

export interface SystemStatus {
	dataDir: string;
	dockerVersion: string | null;
	dockerError: string | null;
	sshAgentSocket: string | null;
	sshAgentAvailable: boolean;
}

export interface CreateWorkspaceRequest {
	repoUrl: string;
	branch?: string;
	name?: string;
}

export type WorkspaceAction = 'start' | 'stop' | 'restart' | 'rebuild';
