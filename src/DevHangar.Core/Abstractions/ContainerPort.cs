namespace DevHangar.Core.Abstractions;

/// <param name="HostPort">Set when the port is published on the host.</param>
public record ContainerPort(int Port, string Protocol, int? HostPort);
