namespace DevHangar.Core.Updates;

public record UpdaterLaunch(string UpdaterImage, string TargetContainerId, string DockerSocketSource, string DataDirectory, string ResultFile, string BakedDirectory, string? Image);
