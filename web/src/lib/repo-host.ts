import type { Credential } from './types';

export interface RepoHost {
	host: string;
	usesSsh: boolean;
}

// user@host:path, the scp-like form git accepts for SSH remotes.
const scpLike = /^(?:[\w.-]+@)?(?<host>[\w.-]+):(?!\/\/)/;

/** The host a repository URL points at, or null for a local path or anything that does not parse. */
export function repoHost(repoUrl: string): RepoHost | null {
	const trimmed = repoUrl.trim();

	if (/^(https?|ssh):\/\//i.test(trimmed)) {
		return parseUrl(trimmed);
	}

	const match = scpLike.exec(trimmed);

	if (!match?.groups) {
		return null;
	}

	return { host: match.groups.host.toLowerCase(), usesSsh: true };
}

function parseUrl(repoUrl: string): RepoHost | null {
	let url: URL;

	try {
		url = new URL(repoUrl);
	} catch {
		return null;
	}

	if (!url.hostname) {
		return null;
	}

	const usesSsh = url.protocol === 'ssh:';

	return { host: url.hostname.toLowerCase(), usesSsh };
}

/**
 * The saved credential to suggest for a repository: one for the same host, preferring the kind that works with the
 * URL (a token for HTTPS, an SSH key for SSH). Null when no credential is for that host.
 */
export function suggestCredential(credentials: Credential[], repoUrl: string): Credential | null {
	const remote = repoHost(repoUrl);

	if (!remote) {
		return null;
	}

	const sameHost = credentials.filter((credential) => credential.host === remote.host);
	const fittingKind = remote.usesSsh ? 'SshKey' : 'Token';
	const fitting = sameHost.find((credential) => credential.kind === fittingKind);

	return fitting ?? sameHost[0] ?? null;
}
