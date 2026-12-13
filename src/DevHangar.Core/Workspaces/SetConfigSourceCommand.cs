using DevHangar.Core.Domain;

namespace DevHangar.Core.Workspaces;

/// <summary>
/// Switches a workspace's config source (design §4.3). For Detached, give a template, ask to copy the repo's
/// config, or give the content directly. With none of those, an existing Detached Config is reused.
/// </summary>
public record SetConfigSourceCommand(ConfigSource Source, Guid? TemplateId, bool CopyFromRepo, string? Content);
