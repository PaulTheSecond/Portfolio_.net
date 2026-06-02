using Microsoft.AspNetCore.Razor.TagHelpers;
using AbstractPlatform.FormEngine.Data.Extensions;
using AbstractPlatform.FormEngine.Data.Entities.Contracts;

namespace AbstractPlatform.FormEngine.Shared.Views.TagHelpers;

[HtmlTargetElement("pdf-table-header", TagStructure = TagStructure.NormalOrSelfClosing)]
public sealed class CustomPdfTableHeaderTagHelper : TagHelper
{
    /// <summary>
    /// Настройки таблицы
    /// </summary>
    [HtmlAttributeName("asp-settings")]
    public IComponentSettings TableSettings { get; set; }


    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if(TableSettings == null)
        {
            throw new ArgumentNullException(nameof(TableSettings));
        }

        output.TagName = "thead";
        output.TagMode = TagMode.StartTagAndEndTag;
        AddColumns(TableSettings.Components, output, TableSettings.CountVerticalNestingDeep());
    }

    private void AddColumns(ICollection<IComponentSettings> columns,TagHelperOutput output, int topRowspan)
    {
        output.Content.AppendHtml("<tr>");
        foreach (var column in columns)
        {
            var colspan = column.CountHorizontalNestingDeep();
            var rowspan = column.Components?.Count > 0 ? 1: topRowspan;

            output.Content.AppendHtml($"<th colspan={colspan} rowspan={rowspan}>{column.Options.Label}</th>");
        }
        output.Content.AppendHtml("</tr>");
        foreach (var column in columns.Where(c => c.Components?.Count > 0))
        {
            AddColumns(column.Components, output, column.CountVerticalNestingDeep());
        }
    }
}
