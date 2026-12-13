namespace DevHangar.Core.Abstractions;

/// <summary>
/// One container of a Docker Compose project. The primary service is the one the devcontainer attaches to.
/// </summary>
public record ComposeService(string Project, string ServiceName, ContainerInfo Container, string Image, bool IsPrimary);
