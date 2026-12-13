using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeSettingsStore : ISettingsStore
{
    private readonly Dictionary<string, string> _values = [];

    public Task<string?> GetAsync(string key, CancellationToken cancellationToken)
    {
        _values.TryGetValue(key, out var value);

        return Task.FromResult(value);
    }

    public Task SetAsync(string key, string value, CancellationToken cancellationToken)
    {
        _values[key] = value;

        return Task.CompletedTask;
    }
}
