using AbstractPlatform.FormEngine.Core;
using AbstractPlatform.FormEngine.Data;
using AbstractPlatform.FormEngine.Data.Models.Concurrency;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NUnit.Framework;

namespace Portfolio_Showcase.Tests.ConcurrencyControl;

[TestFixture]
public sealed class ConcurrencyCheckServiceTests
{
    private ConcurrencyCheckService _service;
    private ICacheStore _cacheStore; // Абстрактный интерфейс кеша
    private ILoggerFactory _loggerFactory;

    [SetUp]
    public void SetUp()
    {
        _cacheStore = Substitute.For<ICacheStore>();
        _loggerFactory = Substitute.For<ILoggerFactory>();
        _service = new ConcurrencyCheckService(_loggerFactory, _cacheStore);
    }

    [Test]
    public async Task CheckToken_WhenTokenMatches_ReturnsTokenModel()
    {
        // Arrange
        var key = "resource-123";
        var token = "valid-token";
        var eTag = "v1";
        var storedModel = new ConcurrencyTokenModel { Key = key, Token = token, ETag = eTag };

        _cacheStore.GetAsync<ConcurrencyTokenModel>(Arg.Any<string>()).Returns(storedModel);

        // Act
        var result = await _service.CheckToken(key, token, eTag);

        // Assert
        Assert.That(result, Is.EqualTo(storedModel));
    }

    [Test]
    public void CheckToken_WhenTokenMismatches_ThrowsConcurrencyException()
    {
        // Arrange
        var key = "resource-123";
        var token = "stale-token";
        var storedModel = new ConcurrencyTokenModel { Key = key, Token = "new-token", ETag = "v2" };

        _cacheStore.GetAsync<ConcurrencyTokenModel>(Arg.Any<string>()).Returns(storedModel);

        // Act & Assert
        Assert.ThrowsAsync<ConcurrencyException>(() => _service.CheckToken(key, token, "v1"));
    }
}
