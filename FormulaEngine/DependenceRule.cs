using AbstractPlatform.FormEngine.Data.Enums.FormTemplates;

namespace AbstractPlatform.FormEngine.Data.Models.FieldDependencies;

public sealed class DependenceRule
{
    public Guid Id { get; set; }

    // TODO: добавить логический опреатор для условий
    public ICollection<DependenceCondition> Conditions { get; set; } = new List<DependenceCondition>();

    public DependenceActionType ActionType { get; set; }

    public ICollection<SimpleTemplateField> Acceptors { get; set; } = new List<SimpleTemplateField>();
}
