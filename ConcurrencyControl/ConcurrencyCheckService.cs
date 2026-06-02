using Microsoft.Extensions.Logging;
using AbstractPlatform.FormEngine.Data.Models.Concurrency;
using AbstractPlatform.FormEngine.Core.Services.Interfaces;

namespace AbstractPlatform.FormEngine.Core.Services;

internal sealed class ConcurrencyCheckService : IConcurrencyCheckService
{
    private readonly ILogger _logger;
    private readonly ICacheStore _cacheStore;

    public ConcurrencyCheckService(
            ILoggerFactory loggerFactory,
            ICacheStore cacheStore)
    {
        _logger = loggerFactory.CreateLogger<ConcurrencyCheckService>();
        _cacheStore = cacheStore;
    }

    public Task UpdateToken(ConcurrencyTokenModel model, string key = null)
    {
        if (model != null)
        {
            var resolvedKey = model.Key ?? key;
            return _cacheStore.SetAsync(GetRedisKey(resolvedKey), model, TimeSpan.FromDays(3));
        }
        return Task.CompletedTask;
    }

    public async Task<ConcurrencyTokenModel> CheckToken(string key, string token, string eTag)
    {
        ConcurrencyTokenModel value = null;
        try
        {
            value = await _cacheStore.GetAsync<ConcurrencyTokenModel>(GetRedisKey(key));
        }
        catch (Exception ex)
        {
            _logger.LogError("Ошибка получения данных {0}. Exception: {1}", nameof(ConcurrencyTokenModel), ex);
            return value;
        }

        if (value != null)
        {
            if (!string.IsNullOrEmpty(token))
            {
                if (value.Token != token)
                {
                    throw new ConcurrencyException("Данные были изменены");
                }
            }
            if (!string.IsNullOrEmpty(eTag))
            {
                if (!value.ETag.Equals(eTag))
                {
                    throw new ConcurrencyException("Данные были изменены");
                }
            }
        }

        return value ?? new ConcurrencyTokenModel { Key = key, Token = Guid.NewGuid().ToString(), ETag = eTag };
    }

    private static string GetRedisKey(string key)
    {
        return $"concurrency:{key}";
    }
}
