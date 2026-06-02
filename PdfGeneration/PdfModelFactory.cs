using AbstractPlatform.FormEngine.Data.Entities.Contracts;
using AbstractPlatform.FormEngine.Data.Enums;
using AbstractPlatform.FormEngine.Data.Models.FieldDependencies;
using AbstractPlatform.FormEngine.Data.Models.Templates.Settings;
using AbstractPlatform.FormEngine.Data.Models.Templates.Settings.Options.Abstract;
using AbstractPlatform.FormEngine.Data.Models.Values;
using AbstractPlatform.FormEngine.Data.Models.Values.Abstract;
using AbstractPlatform.FormEngine.Core.Factories.Interfaces;
using AbstractPlatform.FormEngine.Core.Helpers.Interfaces;
using AbstractPlatform.FormEngine.Core.Models.Pdf;
using AbstractPlatform.FormEngine.Core.Services.Interfaces;

namespace AbstractPlatform.FormEngine.Core.Factories;

/// <inheritdoc />
public sealed class PdfModelFactory : IPdfModelFactory
{
    private readonly ITableComponentHelper _tableComponentHelper;
    private readonly IDependencyRulesCheckService _dependencyRulesCheckService;
    private readonly IFormDataService _formDataService;

    public PdfModelFactory(
        ITableComponentHelper tableComponentHelper,
        IDependencyRulesCheckService dependencyRulesCheckService,
        IFormDataService formDataService)
    {
        _tableComponentHelper = tableComponentHelper;
        _dependencyRulesCheckService = dependencyRulesCheckService;
        _formDataService = formDataService;
    }

    /// <inheritdoc />
    public PdfPresentationModel Create(IFormTemplate formTemplate, ObjectValue objectValue, DependenceRules dependenceRules)
    {

        var rulesResults = _dependencyRulesCheckService.CheckRules(
            dependenceRules,
            _formDataService.GetAllValueModels(objectValue.SectionValues.ToArray()));

        return new PdfPresentationModel
        {
            PrintSettings = formTemplate.PrintSettings,
            Sections = CreateSections(formTemplate.Sections.OfType<SectionSettings>().ToList(), objectValue, rulesResults)
        };
    }

    private ICollection<PdfSection> CreateSections(
        ICollection<SectionSettings> settings,
        ObjectValue objectValue,
        ICollection<DependenceRuleCheckResult> ruleCheckResults)
    {
        var sections = new List<PdfSection>();

        foreach (var sectionSetting in settings)
        {
            sections.Add(new PdfSection
            {
                Name = sectionSetting.Options.Title,
                Components = CreateComponents(sectionSetting.Components, objectValue, ruleCheckResults, sectionSetting.SysName)
            });
        }

        return sections;
    }

    private ICollection<PdfComponent> CreateComponents(
        ICollection<IComponentSettings> components,
        ObjectValue objectValue,
        ICollection<DependenceRuleCheckResult> ruleCheckResults,
        string sectionName = null)
    {
        var pdfComponents = new List<PdfComponent>();

        foreach (var component in components)
        {
            if (_dependencyRulesCheckService
                .SkipByDependencyRule(component.SysName, ruleCheckResults))
            {
                continue;
            }
            pdfComponents.Add(CreatePdfComponent(component, objectValue, ruleCheckResults, sectionName));
        }

        return pdfComponents.Where(x => x != null).ToList();
    }

    private PdfComponent CreatePdfComponent(
        IComponentSettings component,
        ObjectValue objectValue,
        ICollection<DependenceRuleCheckResult> ruleCheckResults,
        string sectionName)
    {
        var optionsBase = component.Options as OptionsBase;
        if (optionsBase == null || !optionsBase.CanPrint)
        {
            return null;
        }

        var pdfComponent = new PdfComponent
        {
            Settings = component
        };

        switch (component)
        {
            case SectionSettings section:
                pdfComponent.Name = section.Options.Title;
                sectionName = pdfComponent.Name;
                break;

            case ComponentGroupSettings groupComponent:
                pdfComponent.Components = CreateComponents(
                    groupComponent.Components, objectValue, ruleCheckResults, sectionName);

                pdfComponent.Name = groupComponent.Options.Label;
                break;

            case ComponentInputTableSettings tableSettings:
                pdfComponent = GetPdfTableComponent(tableSettings, objectValue, sectionName);
                break;
            default:
                pdfComponent.Name = optionsBase.Label;
                break;
        }

        pdfComponent.Value = GetComponentValue(component, objectValue, sectionName);

        return pdfComponent;
    }

    private PdfTableComponent GetPdfTableComponent(ComponentInputTableSettings tableSettings, ObjectValue objectValue, string sectionName)
    {
        var tableValue = objectValue.SectionValues
            .FirstOrDefault(x => x.SysName == sectionName)?.Values
            ?.FirstOrDefault(x => x.SysName == tableSettings.SysName) as TableValueModel;
        var table = new PdfTableComponent
        {
            Settings = tableSettings,
            Name = tableSettings.Options.Label
        };

        if (tableValue == null)
        {
            return table;
        }

        table.Rows = GetTableRows(tableSettings, tableValue);
        table.Totals = tableValue.Totals.Select(x => new PdfTableCell
        {
            Name = x.SysName,
            Value = x?.ToString()
        }).ToList();

        return table;
    }

    private ICollection<PdfTableDataRow> GetTableRows(ComponentInputTableSettings tableSettings, TableValueModel tableValue)
    {
        var allColumns = _tableComponentHelper.GetFlatColumns(
            columns: tableSettings.Components,
            filter: x => x.Type != ComponentType.Group);

        return tableValue.Data.Select(x => new PdfTableDataRow
        {
            Cells = x.Data.Select(x => new PdfTableCell
            {
                Name = x.SysName,
                Value = x?.ToString()
            }).ToList()
        }).ToList();
    }

    private static string GetComponentValue(IComponentSettings component, ObjectValue objectValue, string sectionName)
    {
        ComponentValueModel value = GetValue(component.SysName, objectValue.SectionValues.FirstOrDefault(x => x.SysName == sectionName));

        return value?.ToString();
    }

    private static ComponentValueModel GetValue(string sysName, BaseValueModel objectValue)
    {
        ComponentValueModel result = null;
        if (objectValue == null)
        {
            return result;
        }

        switch (objectValue.Type)
        {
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

                foreach (var value in values)
                {
                    if (value.SysName == sysName)
                    {
                        result = value as ComponentValueModel;
                    }
                    else
                    {
                        result = GetValue(sysName, value);
                    }
                    if (result != null)
                    {
                        break;
                    }
                }
                break;

            case ComponentType.Undefined:
                throw new ArgumentException($"Неизвестный тип компонента: {objectValue.Type}");

            default:
                if (objectValue.SysName == sysName)
                {
                    result = objectValue as ComponentValueModel;
                }
                break;
        }

        return result;
    }
}
