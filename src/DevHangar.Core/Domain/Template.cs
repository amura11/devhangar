namespace DevHangar.Core.Domain;

public enum TemplateSource
{
    User,
    Official,
}

public class Template
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Directory name under templates/ in the Config Store.</summary>
    public string Slug { get; set; } = "";

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    public TemplateSource Source { get; set; } = TemplateSource.User;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
