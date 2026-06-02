using AbstractPlatform.FormEngine.Data.Enums;
using AbstractPlatform.FormEngine.Data.Models.Templates.Settings.Options.Abstract;

namespace AbstractPlatform.FormEngine.Data.Entities.Contracts;

public interface IComponentSettings
{
    string SysName { get; set; }
    ComponentType Type { get; }
    IComponentOptions Options { get; set; }
    ICollection<IComponentSettings> Components { get; set; }
    ValueTypeEnum ValueType { get; }
}

public interface IComponentSettings<T> : IComponentSettings
    where T : IComponentOptions
{
    new T Options { get; set; }
}