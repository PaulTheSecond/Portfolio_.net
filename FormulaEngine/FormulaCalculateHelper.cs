using AbstractPlatform.FormEngine.Data.Entities.Contracts;
using AbstractPlatform.FormEngine.Data.Enums;
using AbstractPlatform.FormEngine.Data.Extensions;
using AbstractPlatform.FormEngine.Core.Helpers.Interfaces;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AbstractPlatform.FormEngine.Core.Helpers;

public sealed class FormulaCalculateHelper : IFormulaCalculateHelper
{
    private static class Functions
    {
        /// <summary>
        /// Возведение в степень
        /// </summary>
        public const string Pow = "pow(";
        /// <summary>
        /// Корень квадратный
        /// </summary>
        public const string Sqrt = "sqrt(";
        /// <summary>
        /// Разделитель аргументов
        /// </summary>
        public const string ArgsDelimeter = ",";
        /// <summary>
        /// Конец функции. (End of function)
        /// </summary>
        public const string Eof = ")";
    }

    private static readonly Dictionary<OperatorType, int> _precedence = new Dictionary<OperatorType, int>()
    {
        { OperatorType.Plus, 1 },
        { OperatorType.Minus, 1 },
        { OperatorType.Multiply, 2 },
        { OperatorType.Divide, 2 }
    };

    private static readonly ICollection<OperatorType> _operators = typeof(OperatorType).GetList<OperatorType>();

    /// <inheritdoc/>
    public string CalculateStringConcatenation(string expression, ICollection<IValueModel> values)
    {
        var matches = Regex.Matches(expression, @"{(?<systemName>\w+)(?::(?<format>[^}]+))?}");
        foreach (Match match in matches)
        {
            var systemName = match.Groups["systemName"].Value;
            var value = values.FirstOrDefault(x => x.SysName == systemName);
            if (value == null)
            {
                continue;
            }
            var format = match.Groups["format"].Value;
            var formattedValue = string.Empty;
            if (format != null)
            {
                formattedValue = value.ToString(format);
            }
            expression = expression.Replace(match.Value, formattedValue);
        }

        return expression;
    }

    /// <inheritdoc/>
    public decimal CalculateMathExpression(string expression, ICollection<IValueModel> values)
    {
        var operatorTokens = _operators.Select(x => x.ToEnumMemberAttrValue()).ToArray();

        var operatorStack = new Stack<OperatorType>();
        var operandStack = new Stack<decimal>();

        for (int i = 0; i < expression.Length; i++)
        {
            var charValue = expression[i];
            if (char.IsWhiteSpace(charValue))
            {
                continue;
            }
            else if (charValue == '{')
            {
                var sysName = "";
                while (i < expression.Length && expression[i] != '}')
                {
                    sysName += expression[i];
                    i++;
                }
                sysName += expression[i];
                var value = GetNumberValue(values, sysName);
                if (value == null)
                {
                    return 0;
                }
                operandStack.Push(value.Value);
            }
            else if (charValue == '(')
            {
                operandStack.Push(CalculateMathExpression(GetExpressionBetweenParentheses(expression, i), values));
                i += GetExpressionBetweenParentheses(expression, i).Length + 1; // добавляем скобку к длине чтобы не проходить лишний цикл
            }
            else if (operatorTokens.Any(x => x.Equals(charValue.ToString())))
            {
                AddOperator(operatorStack, operandStack, charValue);
            }
            else if (char.IsDigit(charValue))
            {
                var number = "";
                while (i < expression.Length && (char.IsDigit(expression[i]) || expression[i] == '.'))
                {
                    number += expression[i];
                    i++;
                }
                i--;
                operandStack.Push(GetNumberValue(values, number).Value);
            }
            else if (char.IsLetter(charValue))
            {
                i += AddFunctionResult(operandStack, values, expression, i);
            }
        }

        CalculateAll(operandStack, operatorStack);

        return operandStack.Pop();
    }

    /// <summary>
    /// Добавляет результат функции в стек операндов на основе заданного выражения и значений.
    /// </summary>
    /// <param name="operandStack">Стек, в который нужно поместить операнд функции.</param>
    /// <param name="values">Коллекция моделей значений для получения операндов.</param>
    /// <param name="expression">Выражение, содержащее функцию.</param>
    /// <param name="i">Начальный индекс функции в выражении.</param>
    /// <returns>Длина операнда функции.</returns>
    /// <exception cref="ArgumentException">Выбрасывается, если операнд функции недействителен.</exception>
    private static int AddFunctionResult(Stack<decimal> operandStack, ICollection<IValueModel> values, string expression, int i)
    {
        var idxEof = expression.IndexOf(Functions.Eof, i);
        var operand = expression.Substring(i, idxEof - i + 1);
        var notMatchKnownFunctions = true;
        if (operand.StartsWith(Functions.Pow) && operand.EndsWith(Functions.Eof))
        {
            var innerExpression = operand.Substring(4, operand.Length - 5);
            var innerOperands = innerExpression.Split(Functions.ArgsDelimeter).Select(x => x.Trim()).ToArray();
            var baseValue = Convert.ToDouble(GetNumberValue(values, innerOperands[0]));
            var exponent = Convert.ToDouble(GetNumberValue(values, innerOperands[1]));
            operandStack.Push(Convert.ToDecimal(Math.Pow(baseValue, exponent)));
            notMatchKnownFunctions = false;
        }
        else if (operand.StartsWith(Functions.Sqrt) && operand.EndsWith(Functions.Eof))
        {
            var innerExpression = operand.Substring(5, operand.Length - 6);
            var value = GetNumberValue(values, innerExpression);
            operandStack.Push(Convert.ToDecimal(Math.Sqrt(Convert.ToDouble(value))));
            notMatchKnownFunctions = false;
        }
        if (notMatchKnownFunctions)
        {
            throw new ArgumentException("Invalid function operand");
        }

        return operand.Length - 1;
    }

    /// <summary>
    /// Добавляет оператор в стек
    /// </summary>
    /// <param name="operatorStack"> Стек операторов. </param>
    /// <param name="operandStack"> Стек операндов. </param>
    /// <param name="charValue"> Значение оператора. </param>
    private static void AddOperator(Stack<OperatorType> operatorStack, Stack<decimal> operandStack, char charValue)
    {
        var operatorToken = charValue.ToString().GetValueByMemberValue<OperatorType>();
        while (operatorStack.Count > 0 && GetOperatorPrecedence(operatorToken) <= GetOperatorPrecedence(operatorStack.Peek()))
        {
            var operand2 = operandStack.Pop();
            var operand1 = operandStack.Pop();
            var operatorTokenToApply = operatorStack.Pop();
            var result = Calculate(operand1, operand2, operatorTokenToApply);
            operandStack.Push(result);
        }
        operatorStack.Push(operatorToken);
    }

    /// <summary>
    /// Вычисляет выражение
    /// </summary>
    /// <param name="operatorStack"> Стек операторов. </param>
    /// <param name="operandStack"> Стек операндов. </param>
    private static void CalculateAll(Stack<decimal> operandStack, Stack<OperatorType> operatorStack)
    {
        while (operatorStack.Count > 0)
        {
            var operatorToken = operatorStack.Pop();
            var operand2 = operandStack.Pop();
            var operand1 = operandStack.Pop();
            var result = Calculate(operand1, operand2, operatorToken);
            operandStack.Push(result);
        }
    }

    /// <summary>
    /// Получает приоритет оператора
    /// </summary>
    /// <param name="operatorToken"> Тип оператора. </param>
    /// <returns> Приоритет оператора. </returns>
    private static int GetOperatorPrecedence(OperatorType operatorToken)
    {
        return _precedence[operatorToken];
    }

    /// <summary>
    /// Получает выражение между скобками
    /// </summary>
    /// <param name="expression"> Выражение. </param>
    /// <param name="start"> Начальный индекс. </param>
    /// <returns> Выражение между скобками. </returns>
    private static string GetExpressionBetweenParentheses(string expression, int start)
    {
        var endOfExpression = expression.LastIndexOf(')');
        return expression.Substring(start + 1, endOfExpression - start - 1);
    }

    /// <summary>
    /// Получает значение числового операнда
    /// </summary>
    /// <param name="values"> Список значений. </param>
    /// <param name="operand"> Операнд. </param>
    /// <returns> Значение числового операнда. </returns>
    /// <exception cref="ArgumentException">Выбрасывается, если операнд значения неизвестен.</exception>
    private static decimal? GetNumberValue(ICollection<IValueModel> values, string operand)
    {
        var cleanOperand = operand.Trim('{', '}');
        var val = values.FirstOrDefault(x => x.SysName == cleanOperand);
        if (val != null)
        {
            if (val == null || !val.Value.HasValue)
            {
                return null;
            }
            return val.Value.GetTypedValue<decimal>();
        }
        else if (decimal.TryParse(cleanOperand, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        throw new ArgumentException("Invalid operand " + operand);
    }

    /// <summary>
    /// Вычисляет выражение
    /// </summary>
    /// <param name="operand1"> Операнд 1. </param>
    /// <param name="operand2"> Операнд 2. </param>
    /// <param name="operatorToken"> Тип оператора. </param>
    /// <returns> Результат вычисления. </returns>
    /// <exception cref="ArgumentException">Выбрасывается, если оператор неизвестен.</exception>
    private static decimal Calculate(decimal operand1, decimal operand2, OperatorType operatorToken)
    {
        return operatorToken switch
        {
            OperatorType.Plus => operand1 + operand2,
            OperatorType.Minus => operand1 - operand2,
            OperatorType.Multiply => operand1 * operand2,
            OperatorType.Divide => operand1 / operand2,
            _ => throw new ArgumentException("Invalid operator " + operatorToken),
        };
    }
}
