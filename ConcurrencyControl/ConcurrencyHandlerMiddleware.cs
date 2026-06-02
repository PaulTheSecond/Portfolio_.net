using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using AbstractPlatform.FormEngine.Data.Attributes.Concurrency;
using AbstractPlatform.FormEngine.Data.Models.Concurrency;
using AbstractPlatform.FormEngine.Web.Extensions;
using AbstractPlatform.FormEngine.Core.Services.Interfaces;
using System.Text;

namespace AbstractPlatform.FormEngine.Web.Midleware;

public sealed class ConcurrencyHandlerMiddleware
{
    public const string HEADERKEY = "Csy-Token";

    private readonly RequestDelegate _next;

    public ConcurrencyHandlerMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context, IConcurrencyCheckService concurrencyCheckService)
    {
        ConcurrencyTokenModel concurrencyTokenModel = null;

        var attrMetaInfo = context.GetEndpointMetadataCollection()
            ?.GetMetadata<ConcurrencyMetaInfoAttribute>();
        if (attrMetaInfo != null)
        {
            concurrencyTokenModel = await CheckConcurrencyToken(context, attrMetaInfo, concurrencyCheckService);
        }

        await _next.Invoke(context);

        var ct = context.Features.Get<IConcurrencyToken>();
        if (ct?.Version != null && concurrencyTokenModel != null)
        {
            var eTag = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(ct.ToString()));
            concurrencyTokenModel.ETag = eTag;
            await UpdateConcurrencyToken(context, concurrencyTokenModel, concurrencyCheckService);
        }
    }

    private async Task<ConcurrencyTokenModel> CheckConcurrencyToken(
        HttpContext context,
        ConcurrencyMetaInfoAttribute metaInfo,
        IConcurrencyCheckService concurrencyCheckService)
    {
        var token = context.Request.Headers[HEADERKEY];
        var eTag = context.Request.Headers[HeaderNames.IfMatch];
        var argId = GetArgumentId(context, metaInfo.Argument);
        metaInfo.Key ??= context.GetRouteValue("controller")?.ToString();

        return await concurrencyCheckService.CheckToken(
            GetConcurrencyTokenKey(metaInfo, argId), token, eTag);
    }

    private static async Task UpdateConcurrencyToken(
        HttpContext context,
        ConcurrencyTokenModel tokenModel,
        IConcurrencyCheckService concurrencyCheckService)
    {
        context.Response.Headers[HEADERKEY] = tokenModel.Token;
        context.Response.Headers[HeaderNames.ETag] = tokenModel.ETag;
        context.Features.Set<IConcurrencyToken>(null); //удляем после использоания
        await concurrencyCheckService.UpdateToken(tokenModel);
    }

    private static string GetArgumentId(HttpContext context, string name)
    {
        var argId = context.GetArgument(name);
        if (string.IsNullOrEmpty(argId))
        {
            throw new NotSupportedException($"Not exists {name} argument in request");
        }
        return argId;
    }

    private static string GetConcurrencyTokenKey(ConcurrencyMetaInfoAttribute attr, string argId)
    {
        return $"{attr.Key}:{argId}";
    }
}
