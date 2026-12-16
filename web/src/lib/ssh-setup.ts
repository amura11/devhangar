export type ClientOs = 'linux' | 'macos' | 'windows';

export interface SshSetupInput {
	os: ClientOs;
	keyPath: string;
	alias: string;
	host: string;
	user: string;
	port: string;
}

export interface CommonSshError {
	message: string;
	meaning: string;
}

export const generatedKeyFileName = 'devhangar_ed25519';
export const defaultKeyPath = `~/.ssh/${generatedKeyFileName}`;

export const commonSshErrors: CommonSshError[] = [
	{
		message: 'no such identity: …: No such file or directory',
		meaning: 'The IdentityFile in your config points at a key that does not exist. Fix the path, or create the key in step 1.'
	},
	{
		message: 'Permission denied (publickey)',
		meaning: 'The host reached you but rejected your key. Run the install step again, and check that User is the account that owns the key on the host.'
	},
	{
		message: 'Could not resolve hostname',
		meaning: 'The alias is not in your config, or HostName is wrong. Check the Host line matches the alias exactly.'
	},
	{
		message: 'Connection refused / Connection timed out',
		meaning: 'sshd is not running on that port, or a firewall is in the way. Check the host and the port.'
	},
	{
		message: 'docker: command not found',
		meaning: 'SSH works, but the docker CLI is not on that user’s PATH. VS Code needs it to attach to containers.'
	}
];

export function validateHostDetails(input: SshSetupInput): string | null {
	if (input.alias.trim() === '' || /\s/.test(input.alias.trim())) {
		return 'The alias is required and cannot contain spaces.';
	}

	if (input.host.trim() === '') {
		return 'The host address is required.';
	}

	if (input.user.trim() === '') {
		return 'The SSH user is required.';
	}

	const port = Number(input.port);

	if (!Number.isInteger(port) || port < 1 || port > 65535) {
		return 'The port must be a number between 1 and 65535.';
	}

	return null;
}

export function generateKeyCommand(input: SshSetupInput): string {
	const keyPath = shellPath(input.keyPath, input.os);
	const comment = `devhangar-${input.alias.trim() || 'host'}`;

	return `ssh-keygen -t ed25519 -f ${keyPath} -C "${comment}"`;
}

export function showPublicKeyCommand(input: SshSetupInput): string {
	const publicKeyPath = shellPath(`${input.keyPath}.pub`, input.os);

	if (input.os === 'windows') {
		return `Get-Content ${publicKeyPath}`;
	}

	return `cat ${publicKeyPath}`;
}

// Windows OpenSSH refuses a private key that other accounts can read, so the permissions are reset as well.
export function placeDownloadedKeyCommand(os: ClientOs): string {
	if (os === 'windows') {
		const source = `"$env:USERPROFILE\\Downloads\\${generatedKeyFileName}"`;
		const target = `"$env:USERPROFILE\\.ssh\\${generatedKeyFileName}"`;

		return [
			'New-Item -ItemType Directory -Force "$env:USERPROFILE\\.ssh" | Out-Null',
			`Move-Item ${source} ${target}`,
			`icacls ${target} /inheritance:r /grant:r "$($env:USERNAME):(R)"`
		].join('\n');
	}

	const target = `~/.ssh/${generatedKeyFileName}`;

	return ['mkdir -p ~/.ssh', `mv ~/Downloads/${generatedKeyFileName} ${target}`, `chmod 600 ${target}`].join('\n');
}

export function installKeyCommand(input: SshSetupInput): string {
	const publicKeyPath = shellPath(`${input.keyPath}.pub`, input.os);
	const target = `${input.user.trim()}@${input.host.trim()}`;
	const port = input.port.trim();

	if (input.os === 'windows') {
		const remote = '"mkdir -p ~/.ssh && cat >> ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys"';

		return `Get-Content ${publicKeyPath} | ssh -p ${port} ${target} ${remote}`;
	}

	return `ssh-copy-id -i ${publicKeyPath} -p ${port} ${target}`;
}

export function configBlock(input: SshSetupInput): string {
	const lines = [`Host ${input.alias.trim()}`, `    HostName ${input.host.trim()}`];

	if (input.port.trim() !== '22') {
		lines.push(`    Port ${input.port.trim()}`);
	}

	lines.push(`    User ${input.user.trim()}`);
	lines.push(`    IdentityFile ${configPath(input.keyPath)}`);
	lines.push('    IdentitiesOnly yes');

	return lines.join('\n');
}

export function appendConfigCommand(input: SshSetupInput): string {
	const block = configBlock(input);

	if (input.os === 'windows') {
		const configFile = '"$env:USERPROFILE\\.ssh\\config"';

		return [`New-Item -ItemType Directory -Force "$env:USERPROFILE\\.ssh" | Out-Null`, `Add-Content -Path ${configFile} -Value @'`, '', block, `'@`].join('\n');
	}

	return ['mkdir -p ~/.ssh', `cat >> ~/.ssh/config <<'EOF'`, '', block, 'EOF', 'chmod 600 ~/.ssh/config'].join('\n');
}

export function testConnectionCommand(input: SshSetupInput): string {
	return `ssh ${input.alias.trim()}`;
}

export function testDockerCommand(input: SshSetupInput): string {
	return `ssh ${input.alias.trim()} docker ps`;
}

export function sshDirectory(os: ClientOs): string {
	if (os === 'windows') {
		return '%USERPROFILE%\\.ssh\\';
	}

	return '~/.ssh/';
}

function configPath(path: string): string {
	const trimmed = path.trim();

	if (/\s/.test(trimmed)) {
		return `"${trimmed}"`;
	}

	return trimmed;
}

// Quoting a path in double quotes stops the shell expanding "~", so it is rewritten to the home directory variable first.
function shellPath(path: string, os: ClientOs): string {
	const trimmed = path.trim();
	const startsWithHome = trimmed.startsWith('~/');

	if (os === 'windows') {
		return windowsShellPath(trimmed, startsWithHome);
	}

	if (startsWithHome) {
		return `"$HOME/${trimmed.slice(2)}"`;
	}

	return `"${trimmed}"`;
}

function windowsShellPath(path: string, startsWithHome: boolean): string {
	if (startsWithHome) {
		const relative = path.slice(2).replaceAll('/', '\\');

		return `"$env:USERPROFILE\\${relative}"`;
	}

	return `"${path}"`;
}
