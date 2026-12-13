namespace DevHangar.Core.Workspaces;

/// <param name="Source">Published (bound on the host), Exposed (declared by the image) or Forwarded (forwardPorts in the config).</param>
public record PortView(int Port, string Protocol, int? HostPort, string Source);
