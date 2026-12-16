import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
	appendConfigCommand,
	configBlock,
	defaultKeyPath,
	generateKeyCommand,
	installKeyCommand,
	placeDownloadedKeyCommand,
	showPublicKeyCommand,
	validateHostDetails,
	type SshSetupInput
} from './ssh-setup.ts';

function input(overrides: Partial<SshSetupInput> = {}): SshSetupInput {
	return {
		os: 'linux',
		keyPath: defaultKeyPath,
		alias: 'sonomi',
		host: 'sonomi.lan',
		user: 'andrew',
		port: '22',
		...overrides
	};
}

describe('configBlock', () => {
	it('omits the port line when the port is 22', () => {
		const block = configBlock(input());

		assert.equal(
			block,
			['Host sonomi', '    HostName sonomi.lan', '    User andrew', '    IdentityFile ~/.ssh/devhangar_ed25519', '    IdentitiesOnly yes'].join('\n')
		);
	});

	it('includes the port line when the port is not 22', () => {
		const block = configBlock(input({ port: '2222' }));

		assert.match(block, /^ {4}Port 2222$/m);
	});

	it('uses the existing key path the user entered', () => {
		const block = configBlock(input({ keyPath: '~/.ssh/id_ed25519' }));

		assert.match(block, /IdentityFile ~\/\.ssh\/id_ed25519$/m);
	});

	it('quotes a key path that contains spaces', () => {
		const block = configBlock(input({ keyPath: '/home/andrew/my keys/id' }));

		assert.match(block, /IdentityFile "\/home\/andrew\/my keys\/id"$/m);
	});
});

describe('generateKeyCommand', () => {
	it('expands the home directory because quotes stop tilde expansion', () => {
		const command = generateKeyCommand(input());

		assert.equal(command, 'ssh-keygen -t ed25519 -f "$HOME/.ssh/devhangar_ed25519" -C "devhangar-sonomi"');
	});

	it('uses the profile directory on Windows', () => {
		const command = generateKeyCommand(input({ os: 'windows' }));

		assert.match(command, /-f "\$env:USERPROFILE\\\.ssh\\devhangar_ed25519"/);
	});
});

describe('installKeyCommand', () => {
	it('uses ssh-copy-id with the port and target on Linux', () => {
		const command = installKeyCommand(input({ port: '2222' }));

		assert.equal(command, 'ssh-copy-id -i "$HOME/.ssh/devhangar_ed25519.pub" -p 2222 andrew@sonomi.lan');
	});

	it('pipes the public key over ssh on Windows, which has no ssh-copy-id', () => {
		const command = installKeyCommand(input({ os: 'windows' }));

		assert.match(command, /^Get-Content "\$env:USERPROFILE\\\.ssh\\devhangar_ed25519\.pub" \| ssh -p 22 andrew@sonomi\.lan /);
		assert.match(command, /authorized_keys/);
	});
});

describe('appendConfigCommand', () => {
	it('appends the block with a quoted heredoc on Linux', () => {
		const command = appendConfigCommand(input());

		assert.match(command, /^mkdir -p ~\/\.ssh\ncat >> ~\/\.ssh\/config <<'EOF'\n/);
		assert.match(command, /\nEOF\nchmod 600 ~\/\.ssh\/config$/);
		assert.ok(command.includes(configBlock(input())));
	});

	it('uses a literal here-string on Windows', () => {
		const command = appendConfigCommand(input({ os: 'windows' }));

		assert.match(command, /Add-Content -Path "\$env:USERPROFILE\\\.ssh\\config" -Value @'\n/);
		assert.match(command, /\n'@$/);
	});
});

describe('validateHostDetails', () => {
	it('accepts complete details', () => {
		assert.equal(validateHostDetails(input()), null);
	});

	it('rejects an alias with spaces', () => {
		assert.notEqual(validateHostDetails(input({ alias: 'my host' })), null);
	});

	it('rejects a port that is not a valid number', () => {
		assert.notEqual(validateHostDetails(input({ port: 'abc' })), null);
		assert.notEqual(validateHostDetails(input({ port: '70000' })), null);
	});

	it('rejects a missing user or host', () => {
		assert.notEqual(validateHostDetails(input({ user: ' ' })), null);
		assert.notEqual(validateHostDetails(input({ host: '' })), null);
	});
});

describe('showPublicKeyCommand', () => {
	it('prints the public key next to the private key on Linux', () => {
		const command = showPublicKeyCommand(input({ keyPath: '~/.ssh/id_ed25519' }));

		assert.equal(command, 'cat "$HOME/.ssh/id_ed25519.pub"');
	});

	it('uses Get-Content on Windows', () => {
		const command = showPublicKeyCommand(input({ os: 'windows', keyPath: '~/.ssh/id_ed25519' }));

		assert.equal(command, 'Get-Content "$env:USERPROFILE\\.ssh\\id_ed25519.pub"');
	});
});

describe('placeDownloadedKeyCommand', () => {
	it('moves the downloaded key into ~/.ssh and restricts it to the owner on Linux', () => {
		const command = placeDownloadedKeyCommand('linux');

		assert.equal(
			command,
			['mkdir -p ~/.ssh', 'mv ~/Downloads/devhangar_ed25519 ~/.ssh/devhangar_ed25519', 'chmod 600 ~/.ssh/devhangar_ed25519'].join('\n')
		);
	});

	it('resets the permissions with icacls on Windows', () => {
		const command = placeDownloadedKeyCommand('windows');

		assert.match(command, /^New-Item -ItemType Directory -Force "\$env:USERPROFILE\\\.ssh" \| Out-Null\n/);
		assert.match(command, /Move-Item "\$env:USERPROFILE\\Downloads\\devhangar_ed25519" "\$env:USERPROFILE\\\.ssh\\devhangar_ed25519"/);
		assert.match(command, /icacls .* \/inheritance:r \/grant:r "\$\(\$env:USERNAME\):\(R\)"$/);
	});
});
