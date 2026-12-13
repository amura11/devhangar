using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using DevHangar.Core.Workspaces;

namespace DevHangar.Core.EnvVars;

public sealed class EnvironmentVariableService(
    IEnvironmentVariableStore store,
    IWorkspaceStore workspaces,
    IContainerEngine containers,
    IEnvironmentApplier applier,
    ISecretProtector protector,
    TimeProvider timeProvider) : IEnvironmentVariableService
{
    public async Task<IReadOnlyList<EnvVarView>> ListAsync(string? workspace, CancellationToken cancellationToken)
    {
        var workspaceId = await ResolveScopeAsync(workspace, cancellationToken);
        var variables = await store.ListAsync(workspaceId, cancellationToken);

        return variables.OrderBy(variable => variable.Name, StringComparer.Ordinal).Select(ToView).ToList();
    }

    public async Task<EnvVarView> CreateAsync(string? workspace, SaveEnvVarCommand command, CancellationToken cancellationToken)
    {
        var name = command.Name?.Trim() ?? "";
        var value = command.Value ?? "";

        Validate(name, value, command.IsSecret);

        var workspaceId = await ResolveScopeAsync(workspace, cancellationToken);
        var existing = await store.ListAsync(workspaceId, cancellationToken);

        if (existing.Any(variable => variable.Name == name))
        {
            throw DevHangarException.Conflict($"A variable named {name} already exists here.");
        }

        var variable = new EnvironmentVariable
        {
            WorkspaceId = workspaceId,
            Name = name,
            Value = command.IsSecret ? protector.Protect(value) : value,
            IsSecret = command.IsSecret,
            UpdatedAt = timeProvider.GetUtcNow(),
        };

        store.Add(variable);
        await store.SaveAsync(cancellationToken);

        return ToView(variable);
    }

    public async Task<EnvVarView> UpdateAsync(Guid id, UpdateEnvVarCommand command, CancellationToken cancellationToken)
    {
        var variable = await RequireAsync(id, cancellationToken);

        if (command.Value is not null && !EnvVarRules.IsValidValue(command.Value))
        {
            throw DevHangarException.Invalid("The value is too long or contains a null character.");
        }

        if (variable.IsSecret && !command.IsSecret && command.Value is null)
        {
            throw DevHangarException.Invalid("Enter the new value to make a secret visible. Secrets are never shown.");
        }

        var plain = command.Value ?? (variable.IsSecret ? protector.Unprotect(variable.Value) : variable.Value);

        variable.Value = command.IsSecret ? protector.Protect(plain) : plain;
        variable.IsSecret = command.IsSecret;
        variable.UpdatedAt = timeProvider.GetUtcNow();

        await store.SaveAsync(cancellationToken);

        return ToView(variable);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var variable = await RequireAsync(id, cancellationToken);

        store.Remove(variable);
        await store.SaveAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EffectiveEnvVar>> GetEffectiveAsync(string workspace, CancellationToken cancellationToken)
    {
        var entry = await workspaces.RequireAsync(workspace, cancellationToken);

        var global = await store.ListAsync(null, cancellationToken);
        var own = await store.ListAsync(entry.Id, cancellationToken);
        var ownNames = own.Select(variable => variable.Name).ToHashSet(StringComparer.Ordinal);
        var globalNames = global.Select(variable => variable.Name).ToHashSet(StringComparer.Ordinal);

        var effective = new List<EffectiveEnvVar>();

        foreach (var variable in global.Where(variable => !ownNames.Contains(variable.Name)))
        {
            effective.Add(new EffectiveEnvVar(variable.Name, variable.IsSecret, Display(variable), EnvVarSource.Global));
        }

        foreach (var variable in own)
        {
            var source = globalNames.Contains(variable.Name) ? EnvVarSource.OverridesGlobal : EnvVarSource.Workspace;
            effective.Add(new EffectiveEnvVar(variable.Name, variable.IsSecret, Display(variable), source));
        }

        return effective.OrderBy(variable => variable.Name, StringComparer.Ordinal).ToList();
    }

    public async Task ApplyToRunningAsync(string workspace, CancellationToken cancellationToken)
    {
        var entry = await workspaces.RequireAsync(workspace, cancellationToken);
        var container = await containers.FindWorkspaceContainerAsync(entry.Id, cancellationToken);

        if (container is null || container.State != "running")
        {
            throw DevHangarException.Conflict("The workspace is not running. Its variables are applied when it starts.");
        }

        var failures = new CollectingLogSink();
        await applier.ApplyAsync(entry, container.Id, failures, cancellationToken);

        if (failures.HasErrors)
        {
            throw new DevHangarException(failures.FirstError);
        }
    }

    private static void Validate(string name, string value, bool isSecret)
    {
        if (!EnvVarRules.IsValidName(name))
        {
            throw DevHangarException.Invalid("A name uses letters, digits and underscores, and does not start with a digit.");
        }

        if (!EnvVarRules.IsValidValue(value))
        {
            throw DevHangarException.Invalid("The value is too long or contains a null character.");
        }

        if (isSecret && value.Length == 0)
        {
            throw DevHangarException.Invalid("A secret needs a value.");
        }
    }

    private async Task<Guid?> ResolveScopeAsync(string? workspace, CancellationToken cancellationToken)
    {
        if (workspace is null)
        {
            return null;
        }

        var entry = await workspaces.RequireAsync(workspace, cancellationToken);

        return entry.Id;
    }

    private async Task<EnvironmentVariable> RequireAsync(Guid id, CancellationToken cancellationToken)
    {
        var variable = await store.FindAsync(id, cancellationToken);

        return variable ?? throw DevHangarException.NotFound("Variable not found.");
    }

    private static string? Display(EnvironmentVariable variable)
    {
        return variable.IsSecret ? null : variable.Value;
    }

    private static EnvVarView ToView(EnvironmentVariable variable)
    {
        return new EnvVarView(variable.Id, variable.Name, variable.IsSecret, Display(variable));
    }
}
