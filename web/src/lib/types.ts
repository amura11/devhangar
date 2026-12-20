export type WorkspaceStatus =
	| 'Creating'
	| 'Cloning'
	| 'NeedsConfig'
	| 'Building'
	| 'Running'
	| 'Stopped'
	| 'Error'
	| 'Deleting';

export type OperationState = 'Queued' | 'Running' | 'Succeeded' | 'Failed' | 'Cancelled';

export type ConfigSource = 'Repo' | 'Detached';

export interface Workspace {
	id: string;
	slug: string;
	displayName: string;
	repoUrl: string;
	branch: string | null;
	repoFolder: string;
	status: WorkspaceStatus;
	credentialId: string | null;
	configSource: ConfigSource;
	materializeDetached: boolean;
	templateId: string | null;
	repoHasConfig: boolean;
	statusMessage: string | null;
	containerName: string | null;
	createdAt: string;
	lastStartedAt: string | null;
	lastOperationId: string | null;
	autoStart: boolean;
	idleStopMinutes: number | null;
	gitUserName: string | null;
	gitUserEmail: string | null;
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
	defaultGitName: string | null;
	defaultGitEmail: string | null;
	idleStopEnabled: boolean;
	idleStopMinutes: number;
	configStoreRemoteUrl: string | null;
	configStoreCredentialId: string | null;
	configStorePushIntervalHours: number;
}

export interface CatalogItem {
	id: string;
	version: string;
	name: string;
	description: string;
	documentationUrl: string | null;
	optionsJson: string | null;
}

export interface DiskUsageEntry {
	type: string;
	totalCount: string;
	active: string;
	size: string;
	reclaimable: string;
}

export interface PortView {
	port: number;
	protocol: string;
	hostPort: number | null;
	source: string;
}

export interface UpdateWorkspaceOptionsRequest {
	displayName: string | null;
	autoStart: boolean;
	idleStopMinutes: number | null;
	gitUserName: string | null;
	gitUserEmail: string | null;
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
	templateId?: string;
	credentialId?: string;
	repoFolder?: string;
}

export type WorkspaceAction = 'start' | 'stop' | 'restart' | 'rebuild' | 'rebuild-no-cache' | 'pull';

export interface WorkspaceConfig {
	source: ConfigSource;
	detachedContent: string | null;
	repoContent: string | null;
	materializeDetached: boolean;
	templateId: string | null;
}

export interface SetConfigSourceRequest {
	source: ConfigSource;
	templateId?: string;
	copyFromRepo?: boolean;
	content?: string;
}

export interface Template {
	id: string;
	slug: string;
	name: string;
	description: string;
	source: string;
	createdAt: string;
	updatedAt: string;
	content: string | null;
}

export interface SaveTemplateRequest {
	name: string;
	description?: string;
	content?: string;
	fromWorkspace?: string;
}

export interface ConfigCommit {
	sha: string;
	message: string;
	committedAt: string;
}

export interface ConfigVersion {
	sha: string;
	content: string;
	diff: string;
}

export interface GitCommit {
	sha: string;
	subject: string;
	committedAt: string;
}

export interface GitStatus {
	branch: string | null;
	changedFileCount: number;
	isDirty: boolean;
	ahead: number;
	behind: number;
	hasUpstream: boolean;
	lastCommit: GitCommit | null;
}

export interface AuthorizedKey {
	id: string;
	type: string;
	fingerprint: string;
	label: string;
	line: string;
}

export interface SshServerInfo {
	enabled: boolean;
	running: boolean;
	error: string | null;
	port: number;
	user: string;
	defaultAlias: string;
	hostKeyFingerprint: string | null;
	keys: AuthorizedKey[];
}

export interface GeneratedClientKey {
	key: AuthorizedKey;
	privateKey: string;
}

export interface AuthStatus {
	required: boolean;
	passwordSet: boolean;
	authenticated: boolean;
}

export interface Credential {
	id: string;
	label: string;
	kind: string;
	host: string;
	username: string | null;
	publicKey: string | null;
	createdAt: string;
}

export interface CreateCredentialRequest {
	label: string;
	host: string;
	username?: string;
	kind?: 'Token' | 'SshKey';
	token?: string;
	/** For an SSH key: a private key to import. Empty or missing generates a new key. */
	privateKey?: string;
}

export interface HostKey {
	keyType: string;
	fingerprint: string;
	line: string;
}

export interface HostKeyCheck {
	host: string | null;
	port: number;
	usesSsh: boolean;
	isTrusted: boolean;
	keys: HostKey[];
}

export type CheckStatus = 'Pass' | 'Warn' | 'Fail';

export interface SystemCheck {
	name: string;
	status: CheckStatus;
	detail: string;
}

export interface ComposeService {
	name: string;
	containerName: string;
	state: string;
	image: string;
	isPrimary: boolean;
}

export interface UpdateCheck {
	checkedAt: string;
	updateAvailable: boolean | null;
	latestDigest: string | null;
	error: string | null;
}

export interface UpdateOutcome {
	state: 'Succeeded' | 'UpToDate' | 'RolledBack' | 'Failed';
	message: string;
	image: string;
	finishedAt: string;
}

export interface UpdateStatus {
	version: string;
	image: string | null;
	canSelfUpdate: boolean;
	reason: string | null;
	inProgress: boolean;
	lastCheck: UpdateCheck | null;
	lastUpdate: UpdateOutcome | null;
}

export interface UpdateSettings {
	checkEnabled: boolean;
	autoUpdateEnabled: boolean;
	windowStartHour: number;
	windowEndHour: number;
}

export interface EnvVar {
	id: string;
	name: string;
	isSecret: boolean;
	/** Null for a secret: its value is never sent back. */
	value: string | null;
}

export type EnvVarSource = 'Global' | 'Workspace' | 'OverridesGlobal';

export interface EffectiveEnvVar {
	name: string;
	isSecret: boolean;
	value: string | null;
	source: EnvVarSource;
}
