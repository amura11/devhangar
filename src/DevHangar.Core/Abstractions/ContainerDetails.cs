namespace DevHangar.Core.Abstractions;

public record ContainerDetails(IReadOnlyDictionary<string, string> Labels, IReadOnlyList<ContainerPort> Ports);
