using AbstractPlatform.FormEngine.Data.Models.Values;

namespace AbstractPlatform.FormEngine.Data.Entities.Contracts;

public interface IValueModel
{
    string SysName { get; set; }

    UniversalValue Value { get; set; }

    T GetTypedValue<T>();

    string ToString(string format);
}
