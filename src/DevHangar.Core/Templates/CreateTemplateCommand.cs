namespace DevHangar.Core.Templates;

/// <summary>
/// Give <see cref="Content"/>, or the slug of a workspace whose Detached Config becomes the template.
/// </summary>
public record CreateTemplateCommand(string Name, string? Description, string? Content, string? FromWorkspace);
