using AbstractPlatform.FormEngine.Core;
using AbstractPlatform.FormEngine.Data.Models.Values;
using NUnit.Framework;

namespace Portfolio_Showcase.Tests.FormulaEngine;

[TestFixture]
public sealed class FormulaCalculateHelperTests
{
    private FormulaCalculateHelper _helper;

    [SetUp]
    public void SetUp()
    {
        _helper = new FormulaCalculateHelper();
    }

    [Test]
    public void CalculateMathExpression_SimpleAlgebra_ReturnsCorrectValue()
    {
        // Arrange
        var variables = new List<IValueModel>
        {
            new ComponentValueModel { SysName = "a", Value = new UniversalValue(10m) },
            new ComponentValueModel { SysName = "b", Value = new UniversalValue(5m) }
        };
        var expression = "({a} + {b}) * 2";

        // Act
        var result = _helper.CalculateMathExpression(expression, variables);

        // Assert
        Assert.That(result, Is.EqualTo(30m));
    }

    [Test]
    public void CalculateStringConcatenation_WithTemplate_FormatsCorrectly()
    {
        // Arrange
        var variables = new List<IValueModel>
        {
            new ComponentValueModel { SysName = "user", Value = new UniversalValue("Alice") }
        };
        var template = "Hello, {user}!";

        // Act
        var result = _helper.CalculateStringConcatenation(template, variables);

        // Assert
        Assert.That(result, Is.EqualTo("Hello, Alice!"));
    }
}
