using System.Text.RegularExpressions;
using AbstractPlatform.FormEngine.Core.Factories.Interfaces;
using AbstractPlatform.FormEngine.Core.Services.Interfaces;
using AbstractPlatform.FormEngine.Core.Models.Pdf;
using AbstractPlatform.FormEngine.Data.Entities.Abstract;
using AbstractPlatform.FormEngine.Web.Template.Services.Interfaces;
using AbstractPlatform.FormEngine.Data.Models.Templates.Settings;
using AbstractPlatform.FormEngine.Data.Models.Values;
using AbstractPlatform.FormEngine.Data.Models.Values.Abstract;
using AbstractPlatform.FormEngine.Data.Enums;

namespace AbstractPlatform.FormEngine.Core.Services;

public sealed class FormPdfGenerationService<TObjectKey, TObject, TValue, TMatView> : IFormPdfGenerationService<TObjectKey, TObject, TValue, TMatView>
    where TValue : FormValue<TObjectKey, TObject>
    where TObject : class, IBaseEntity
    where TMatView : FormValueMaterializedView<TObjectKey, TObject, TValue>, new()
{
    private readonly IPdfModelFactory _pdfModelFactory;
    private readonly IPdfServiceNew _pdfService;
    private readonly IFormValuesService<TObjectKey, TObject, TValue, TMatView> _formValuesService;
    private readonly ITemplateSettingsService _settingsService;
    private readonly IFieldDependencyService _fieldDependencyService;

    public FormPdfGenerationService(
        IPdfModelFactory pdfModelFactory,
        IPdfServiceNew pdfService,
        IFormValuesService<TObjectKey, TObject, TValue, TMatView> formValuesService,
        ITemplateSettingsService settingsService,
        IFieldDependencyService fieldDependencyService)
    {
        _pdfModelFactory = pdfModelFactory;
        _pdfService = pdfService;
        _formValuesService = formValuesService;
        _settingsService = settingsService;
        _fieldDependencyService = fieldDependencyService;
    }

    public async Task<Stream> GetDocumentStream(TObjectKey objectId, CancellationToken cancellation)
    {
        var formValue = await _formValuesService.GetValue(objectId, includeObject: true, cancellation);
        var formValueData = formValue.DraftValue ??
                formValue.Value ??
                throw new NotFoundException($"Не найдены данные для объекта {typeof(TObject).Name} с Id={objectId}");

        var settings = await _settingsService.GetSettingsEntity(formValue.TemplateSysName, cancellation);

        var dependencyRules = await _fieldDependencyService.GetRules(formValue.TemplateSysName, cancellation);

        var pdfModel = _pdfModelFactory.Create(settings, formValueData, dependencyRules);
        pdfModel.FileDownloadUrl = GetFileDownloadUrl(objectId);
        FillDocumentNumber(pdfModel, formValue.Object);

        var numberLengthLimit = 12;

        var diff = pdfModel.DocumentNumber.Length - numberLengthLimit;

        var leftSpaces = new string(' ', 65 - (int)Math.Round((double)(diff * 3) / 2));
        var rightSpaces = new string(' ', 65 - (int)Math.Round((double)(diff * 3) / 2));

        var pdfStream = await _pdfService.GeneratePdfFromRazorView(new GeneratePdfFromRazorViewInput
        {
            ViewName = "FormPrintView",
            Model = pdfModel,
            SkipNumberFirstPage = false,
            FooterText = @$"{DateTime.Now:dd.MM.yyyy HH:mm:ss}{leftSpaces}Номер документа ""{pdfModel.PrintSettings.DocumentTypeName}"" {pdfModel.DocumentNumber}{rightSpaces}Страница [page] из [count]",
        }, new PdfMetaSettings
        {
            Title = pdfModel.PrintSettings?.DocumentTypeName ?? string.Empty
        },
        cancellation);

        return pdfStream;
    }

    private void FillDocumentNumber(PdfPresentationModel pdfModel, TObject valueObject)
    {
        pdfModel.DocumentNumber = "123/123413";
    }

    private string GetFileDownloadUrl(TObjectKey objectId)
    {
        return $"/form/api/v2/{objectId}/file/{{0}}";
    }

    private void ResolveTemplates(PrintSettings printSettings, ObjectValue objectValue)
    {
        printSettings.Title = ResolveTemplate(printSettings.Title, objectValue);
        printSettings.DocumentTypeName = ResolveTemplate(printSettings.DocumentTypeName, objectValue);
    }

    private string ResolveTemplate(string template, ObjectValue objectValue)
    {
        var regex = new Regex(@"{([^}]+)}");
        var matches = regex.Matches(template);

        foreach (Match match in matches)
        {
            var sysName = match.Groups[1].Value;

            var value = FindValue(objectValue, sysName);

            if (value != null)
            {
                template = template.Replace(match.Value, value);
            }
        }

        return template;
    }

    private string FindValue(ObjectValue objectValue, string sysName)
    {
        foreach (var section in objectValue.SectionValues)
        {
            var value = FindValue(section, sysName);
            if (value != null)
            {
                return value;
            }
        }

        return null;
    }
    private string FindValue(BaseValueModel objectValue, string sysName)
    {
        BaseValueModel value = null;

        var nestedGroupValues = new List<BaseValueModel>();

        switch (objectValue.Type)
        {
            case ComponentType.Undefined:
                return null;

            case ComponentType.Section:
            case ComponentType.Group:
                var values = Array.Empty<BaseValueModel>();
                if (objectValue is GroupValueModel gm)
                {
                    values = gm.Values;
                }
                if (objectValue is SectionValueModel sm)
                {
                    values = sm.Values;
                }
                value = values.FirstOrDefault(v => v.SysName == sysName);
                nestedGroupValues = values.Where(v => v.Type == ComponentType.Group).ToList();
                break;
            default:
                if (objectValue.SysName == sysName)
                {
                    value = objectValue;
                }
                break;
        }

        if (value != null)
        {
            return value.ToString();
        }

        foreach (var group in nestedGroupValues)
        {
            var nestedValue = FindValue(group, sysName);

            if (nestedValue != null)
            {
                return nestedValue;
            }
        }

        return null;
    }
}
