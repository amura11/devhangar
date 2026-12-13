namespace DevHangar.Api.Contracts;

public record ComposeServiceDto(string Name, string ContainerName, string State, string Image, bool IsPrimary);
