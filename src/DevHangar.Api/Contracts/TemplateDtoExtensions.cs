using DevHangar.Core.Domain;
using DevHangar.Core.Templates;

namespace DevHangar.Api.Contracts;

public static class TemplateDtoExtensions
{
    /// <summary>
    /// Summary form for lists, without the config text.
    /// </summary>
    public static TemplateDto ToDto(this Template template)
    {
        return ToDto(template, content: null);
    }

    public static TemplateDto ToDto(this TemplateView view)
    {
        return ToDto(view.Template, view.Content);
    }

    private static TemplateDto ToDto(Template template, string? content)
    {
        return new TemplateDto(
            template.Id,
            template.Slug,
            template.Name,
            template.Description,
            template.Source,
            template.CreatedAt,
            template.UpdatedAt,
            content);
    }
}
