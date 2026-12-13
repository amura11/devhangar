<script lang="ts">
	import { basicSetup } from 'codemirror';
	import { EditorState } from '@codemirror/state';
	import { EditorView } from '@codemirror/view';
	import { json5, json5ParseLinter } from 'codemirror-json5';
	import { linter } from '@codemirror/lint';
	import { json5Schema } from 'codemirror-json-schema/json5';
	import { loadDevcontainerSchema } from '$lib/config-schema';

	let {
		value = $bindable(''),
		readonly = false
	}: { value: string; readonly?: boolean } = $props();

	let container: HTMLElement;
	let view: EditorView | undefined;

	function createView(schema: object | null) {
		const extensions = [
			basicSetup,
			json5(),
			linter(json5ParseLinter()),
			EditorState.readOnly.of(readonly),
			EditorView.updateListener.of((update) => {
				if (update.docChanged) {
					value = update.state.doc.toString();
				}
			})
		];

		if (schema) {
			extensions.push(json5Schema(schema as never));
		}

		view = new EditorView({
			parent: container,
			state: EditorState.create({ doc: value, extensions })
		});
	}

	async function start() {
		let schema: object | null = null;

		try {
			schema = await loadDevcontainerSchema();
		} catch {
			// Editing still works without schema hints.
		}

		createView(schema);
	}

	$effect(() => {
		start();

		return () => view?.destroy();
	});

	// Replace the document when the parent changes the value from outside, for example after a restore.
	$effect(() => {
		const current = view?.state.doc.toString();

		if (view && current !== value) {
			view.dispatch({ changes: { from: 0, to: current?.length ?? 0, insert: value } });
		}
	});
</script>

<div bind:this={container} class="overflow-hidden rounded-container border border-surface-300-700 text-sm"></div>
