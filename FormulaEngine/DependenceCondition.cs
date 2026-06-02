using AbstractPlatform.FormEngine.Data.Enums.FormTemplates;

namespace AbstractPlatform.FormEngine.Data.Models.FieldDependencies;

public sealed class DependenceCondition
{
    public SimpleTemplateField Field { get; set; }

    public ConditionOperatorType Operator { get; set; }

    public object Operand { get; set; }
}
