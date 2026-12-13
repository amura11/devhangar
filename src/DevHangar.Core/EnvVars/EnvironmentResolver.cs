using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;

namespace DevHangar.Core.EnvVars;

public sealed class EnvironmentResolver(IEnvironmentVariableStore store, ISecretProtector protector) : IEnvironmentResolver
{
    public async Task<IReadOnlyDictionary<string, string>> ResolveAsync(Guid workspaceId, CancellationToken cancellationToken)
    {
        var resolved = new Dictionary<string, string>(StringComparer.Ordinal);

        var global = await store.ListAsync(null, cancellationToken);
        var own = await store.ListAsync(workspaceId, cancellationToken);

        foreach (var variable in global.Concat(own))
        {
            resolved[variable.Name] = ReadValue(variable);
        }

        return resolved;
    }

    private string ReadValue(EnvironmentVariable variable)
    {
        return variable.IsSecret ? protector.Unprotect(variable.Value) : variable.Value;
    }
}
