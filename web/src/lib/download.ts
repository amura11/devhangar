/** Saves text as a file through the browser, for secrets that exist only in one response. */
export function downloadTextFile(fileName: string, text: string): void {
	const content = text.endsWith('\n') ? text : text + '\n';
	const url = URL.createObjectURL(new Blob([content], { type: 'text/plain' }));
	const link = document.createElement('a');
	link.href = url;
	link.download = fileName;
	link.click();
	URL.revokeObjectURL(url);
}
