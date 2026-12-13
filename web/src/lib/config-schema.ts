/**
 * The official devcontainer.json schema is bundled in static/. The editor's JSON Schema library targets an older
 * draft, so keywords it cannot evaluate are removed to avoid false errors (checked against Draft04 in Node). The server still validates on save.
 */
export async function loadDevcontainerSchema(): Promise<object> {
	const response = await fetch('/devcontainer.schema.json');
	const schema = await response.json();

	delete schema.unevaluatedProperties;
	delete schema.$schema;
	schema.oneOf = schema.oneOf.filter(isNotStrictBranch);

	return schema;
}

// The schema's second top-level branch only lists the common properties with additionalProperties: false.
// Without unevaluatedProperties support it would also match ordinary configs and trigger a false "matches multiple" error.
function isNotStrictBranch(branch: Record<string, unknown>): boolean {
	return branch.additionalProperties !== false;
}

export const starterConfig = `{
	"name": "my-workspace",
	"image": "mcr.microsoft.com/devcontainers/base:ubuntu"
}
`;
