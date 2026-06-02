using AbstractPlatform.FormEngine.Data.Enums;
using AbstractPlatform.FormEngine.Data.Enums.FormTemplates;
using AbstractPlatform.FormEngine.Data.Models.FieldDependencies;
using AbstractPlatform.FormEngine.Data.Models.Values;
using AbstractPlatform.FormEngine.Data.Models.Values.Abstract;
using AbstractPlatform.FormEngine.Core.Services.Interfaces;

namespace AbstractPlatform.FormEngine.Core.Services;

internal class DependencyRulesCheckService : IDependencyRulesCheckService
{
    public ICollection<DependenceRuleCheckResult> CheckRules(DependenceRules rules, ICollection<BaseValueModel> values)
    {
        var result = new List<DependenceRuleCheckResult>(rules.Rules.Length);

        foreach (var rule in rules.Rules)
        {
            result.Add(new DependenceRuleCheckResult
            {
                ActionType = rule.ActionType,
                Fields = rule.Acceptors,
                ConditionResult = CalculateCondition(
                    group: new DependenceConditionGroup // TODO переделать на группы из самого правила
                    {
                        Conditions = rule.Conditions,
                        Type = LogicalOperatorType.And
                    },
                    values: values)
            });
        }

        return result;
    }

    public bool SkipByDependencyRule(string sysName, ICollection<DependenceRuleCheckResult> dependenceRulesResults)
    {
        var ruleCheckResult = dependenceRulesResults.FirstOrDefault(
                r => r.Fields.Any(
                    x => x.SysName == sysName || x.SysName == $"{sysName}_start"
                        || x.SysName == $"{sysName}_end")
                );
        if (ruleCheckResult == null)
        {
            return false;
        }

        switch (ruleCheckResult.ActionType)
        {
            case DependenceActionType.Show:
                return ruleCheckResult.ConditionResult ? false : true; // если не выполняется условие, то компонент скрыт и проверять не нужно

            // в остальных случаях требуется проверка заполненности
            case DependenceActionType.Undefined:
            default:
                return false;
        }
    }

    private static bool CalculateCondition(DependenceConditionGroup group, ICollection<BaseValueModel> values)
    {
        var result = group.Type == LogicalOperatorType.And ? true : false;
        foreach (var condition in group.Conditions)
        {
            var conditionResult = false;
            var value = values.OfType<ComponentValueModel>().FirstOrDefault(x => x.SysName == condition.Field.SysName);
            switch (condition.Operator)
            {
                case ConditionOperatorType.Filled:
                    conditionResult = !string.IsNullOrEmpty(value?.ToString());
                    break;
                case ConditionOperatorType.NotFilled:
                    conditionResult = string.IsNullOrEmpty(value?.ToString());
                    break;
                case ConditionOperatorType.Undefined:
                default:
                    throw new ArgumentException("Неизвестный оператор " + condition.Operator);
            }
            if (group.Type == LogicalOperatorType.And)
            {
                result = result && conditionResult;
            }
            else if (group.Type == LogicalOperatorType.Or)
            {
                result = result || conditionResult;
            }
        }

        foreach (var innerGroup in group.Groups)
        {
            var innerGroupResult = CalculateCondition(innerGroup, values);
            if (group.Type == LogicalOperatorType.And)
            {
                result = result && innerGroupResult;
            }
            else if (group.Type == LogicalOperatorType.Or)
            {
                result = result || innerGroupResult;
            }
        }

        return result;
    }
}
