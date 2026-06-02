namespace AbstractPlatform.FormEngine.Data.Attributes.Concurrency;

[AttributeUsage(AttributeTargets.Method, Inherited = true)]
public sealed class ConcurrencyMetaInfoAttribute : Attribute
{
    public ConcurrencyMetaInfoAttribute()
    {
    }

    public string Key { set; get; }

    public string Argument { set; get; } = "id";
}
