namespace DevHangar.Core.Workspaces;

public record ConnectInfo(string? VscodeUri, string? CliCommand, IReadOnlyList<string> ManualSteps, string? Warning);
