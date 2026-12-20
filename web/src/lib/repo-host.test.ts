import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { repoHost, suggestCredential } from './repo-host.ts';
import type { Credential } from './types.ts';

function credential(overrides: Partial<Credential> = {}): Credential {
	return {
		id: 'token-1',
		label: 'Forgejo',
		kind: 'Token',
		host: 'git.example.com',
		username: 'andrew',
		publicKey: null,
		createdAt: '2026-12-20T00:00:00Z',
		...overrides
	};
}

describe('repoHost', () => {
	it('reads the host of an HTTPS URL, lowercased and without user or port', () => {
		assert.deepEqual(repoHost('https://andrew@Git.Example.com:3000/owner/repo.git'), {
			host: 'git.example.com',
			usesSsh: false
		});
	});

	it('reads the host of an ssh:// URL', () => {
		assert.deepEqual(repoHost('ssh://git@git.example.com:2222/owner/repo.git'), {
			host: 'git.example.com',
			usesSsh: true
		});
	});

	it('reads the host of an scp-like SSH remote', () => {
		assert.deepEqual(repoHost('git@github.com:owner/repo.git'), { host: 'github.com', usesSsh: true });
	});

	it('returns null for a local path or an incomplete URL', () => {
		assert.equal(repoHost('/srv/repos/local'), null);
		assert.equal(repoHost('https://'), null);
		assert.equal(repoHost(''), null);
	});
});

describe('suggestCredential', () => {
	const token = credential();
	const key = credential({ id: 'key-1', kind: 'SshKey' });
	const other = credential({ id: 'other', host: 'github.com' });

	it('suggests the token for an HTTPS URL on the same host', () => {
		const suggested = suggestCredential([other, key, token], 'https://git.example.com/owner/repo');

		assert.equal(suggested?.id, 'token-1');
	});

	it('suggests the SSH key for an SSH URL on the same host', () => {
		const suggested = suggestCredential([token, key], 'git@git.example.com:owner/repo.git');

		assert.equal(suggested?.id, 'key-1');
	});

	it('falls back to any credential for the host when none has the fitting kind', () => {
		const suggested = suggestCredential([key], 'https://git.example.com/owner/repo');

		assert.equal(suggested?.id, 'key-1');
	});

	it('suggests nothing when no credential is for the host', () => {
		assert.equal(suggestCredential([other], 'https://git.example.com/owner/repo'), null);
		assert.equal(suggestCredential([token], 'not a url'), null);
	});
});
