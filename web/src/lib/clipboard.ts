// navigator.clipboard only exists in secure contexts (HTTPS or localhost), and DevHangar is usually served over plain HTTP on a LAN address.
export async function copyText(text: string): Promise<boolean> {
	if (window.isSecureContext && navigator.clipboard) {
		try {
			await navigator.clipboard.writeText(text);

			return true;
		} catch {
			// Permission was refused, so fall through to the legacy path.
		}
	}

	return copyWithSelection(text);
}

function copyWithSelection(text: string): boolean {
	const textarea = document.createElement('textarea');
	textarea.value = text;
	textarea.setAttribute('readonly', '');
	textarea.style.position = 'fixed';
	textarea.style.top = '0';
	textarea.style.opacity = '0';

	// An open modal dialog makes everything outside it inert, so the textarea has to live inside it to be selectable.
	const openDialog = document.querySelector('dialog[open]');
	const container = openDialog ?? document.body;
	container.appendChild(textarea);

	textarea.select();
	textarea.setSelectionRange(0, text.length);

	let copied = false;

	try {
		copied = document.execCommand('copy');
	} catch {
		copied = false;
	}

	container.removeChild(textarea);

	return copied;
}
