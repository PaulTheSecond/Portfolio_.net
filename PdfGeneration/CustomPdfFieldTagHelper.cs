using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using AbstractPlatform.FormEngine.Core.Models.Pdf;

namespace AbstractPlatform.FormEngine.Shared.Views.TagHelpers;

[HtmlTargetElement("pdf-field", TagStructure = TagStructure.NormalOrSelfClosing)]
public sealed class CustomPdfFieldTagHelper : TagHelper
{
    /// <summary>
    /// Определяет, показывать ли данный элемент или нет
    /// </summary>
    [HtmlAttributeName("asp-is-hide")]
    public bool IsHide { get; set; }

    /// <summary>
    /// Значение поля
    /// </summary>
    [HtmlAttributeName("asp-value")]
    public object Value { get; set; }

    /// <summary>
    /// Окрашивать ли текст в красный цвет
    /// </summary>
    [HtmlAttributeName("asp-is-required")]
    public bool IsRequired { get; set; }

    /// <summary>
    /// Название поля. Обычно берется из тела хэлпера, может браться из параметра, или аттрибута
    /// </summary>
    [HtmlAttributeName("asp-title")]
    public string Title { get; set; }

    /// <summary>
    /// Выводит заголовок элементом текст, а не h
    /// </summary>
    [HtmlAttributeName("asp-is-sub-item")]
    public bool IsSubItem { get; set; } = false;

    /// <summary>
    /// Выводит заголовок элементом текст, а не h
    /// </summary>
    [HtmlAttributeName("asp-file-download-url")]
    public string FileDownloadUrl { get; set; }

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; }

    private const string _UNFILLED_TEXT = "не заполнено";

    private readonly IFileMetadataService _fileMetadataService;

    public CustomPdfFieldTagHelper(IFileMetadataService fileMetadataService)
    {
        _fileMetadataService = fileMetadataService;
    }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        if (IsHide)
        {
            output.Content.SetHtmlContent("<p></p>");
            return;
        }

        //Загрузка заголовка и др настроек
        await LoadTitle(output);
        output.PreElement.SetHtmlContent(SetTitle(Title, IsSubItem));

        //Если есть сложная вьха- выводим её тело в див.
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Content.SetHtmlContent(await GetComponentValue(Value, output));
    }

    private async Task LoadTitle(TagHelperOutput output)
    {
        //Настройки передали как параметры
        var target = await output.GetChildContentAsync();
        Title = target.GetContent();
    }

    private static string SetTitle(string title, bool isSubItem)
    {
        if (!isSubItem)
        {
            return $@"<span class='bold'>{title}</span>";
        }

        //Актуально для кастомной части, когда там под одним заголовком 2 элемента.
        //Дубликат заголовка мы не выводим, а вот отступ нужен
        return string.IsNullOrWhiteSpace(title) ?
            $@"<br/>" :
            $@"<span>{title}</span>";
    }

    private async Task<string> GetComponentValue(object value, TagHelperOutput output)
    {
        if (value is IEnumerable<object> items)
        {
            return IsCollectionEmpty(items) ?
                GetRequiredUnfilledText(output, IsRequired) :
                GetCollectionValue(items);
        }

        var componentValue = await GetValueAsString(value);
        return string.IsNullOrWhiteSpace(componentValue) ?
            GetRequiredUnfilledText(output, IsRequired) :
            componentValue;
    }

    private static string GetRequiredUnfilledText(TagHelperOutput output, bool isRequired)
    {
        if (isRequired)
        {
            output.Attributes.Add("class", "red");
        }

        return _UNFILLED_TEXT;
    }

    private async Task<string> GetValueAsString(object obj)
    {
        if(obj is PdfComponent component)
        {
            return component.Settings.Type == Service.Form.Data.Enums.ComponentType.InputFile ?
                await GetFilesValue(component.Value) :
                component.Value;
        }

        var value = obj as string;
        if (obj is DateTime dateTime)
        {
            value = dateTime.ToString("dd.MM.yyyy");
        }
        if (bool.TryParse(obj?.ToString(), out var parsedBool))
        {
            value = parsedBool ? "Да" : "Нет";
        }

        return value;
    }

    private static bool IsCollectionEmpty(IEnumerable<object> items)
    {
        if (items is null)
        {
            return true;
        }

        return items.Any() == false ||
            (items.Any() && items.All(t => string.IsNullOrWhiteSpace(t?.ToString())));
    }

    private static string GetCollectionValue(IEnumerable<object> items)
    {
        return items?.Aggregate(string.Empty, (current, item) => current + $"<p class='list'>&#8226;&nbsp;{item}</p>");
    }

    private async Task<string> GetFilesValue(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        try
        {
            var filesIds = value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray();
            if (filesIds.Length == 0)
            {
                return string.Empty;
            }


            var objectId = ViewContext.ViewData.GetValueOrDefault("ObjectId");
            var files = await _fileMetadataService.GetMetadataAsync(filesIds, TenantIdConstants.MinfinTenantId);
            return string.Join(" ", files.Select(f =>
                string.IsNullOrWhiteSpace(FileDownloadUrl)
                    ? $"<div><span>{f.Name}</span></div>"
                    : $"<a class='form-link' target=\"_blank\" href=\"{string.Format(FileDownloadUrl, f.Id)}\">{f.Name}</a>"));
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }
}
