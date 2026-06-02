using AbstractPlatform.FormEngine.Data.Converters.Shared;
using AbstractPlatform.FormEngine.Data.Entities.Contracts;
using AbstractPlatform.FormEngine.Data.Enums;
using AbstractPlatform.FormEngine.Data.Extensions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using System.Reflection;

namespace AbstractPlatform.FormEngine.Data.Converters.Newtonsoft;

public sealed class ComponentSettingsConverter : JsonConverter<IComponentSettings>
{
    private static readonly Dictionary<ComponentType, Type> _dict = new Dictionary<ComponentType, Type>();

    static ComponentSettingsConverter()
    {
        FIllTypes();
    }

    public override IComponentSettings ReadJson(JsonReader reader, Type objectType, IComponentSettings existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        var jsonObject = JObject.Load(reader);
        var typeString = jsonObject[ValueFieldNames.Type].ToString();

        if (string.IsNullOrEmpty(typeString))
        {
            throw new JsonException();
        }
        var componentType = typeString.GetValueByMemberValue<ComponentType>();

        if (_dict.TryGetValue(componentType, out var type))
        {
            var component = Activator.CreateInstance(type);
            serializer.Populate(jsonObject.CreateReader(), component);
            return (IComponentSettings)component;
        }

        throw new JsonException($"Указан незарегистрированный тип компонента {typeString}.");
    }

    public override void WriteJson(JsonWriter writer, IComponentSettings value, JsonSerializer serializer)
    {
        var jsonToken = JToken.FromObject(value, JsonSerializer.Create(new JsonSerializerSettings()
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            DefaultValueHandling = DefaultValueHandling.Include
        }));
        jsonToken.WriteTo(writer);
    }

    private static void FIllTypes()
    {
        var types = Assembly.GetAssembly(typeof(IComponentSettings)).GetTypes()
            .Where(x => x.IsSealed && x.GetInterfaces().Any(x => x == typeof(IComponentSettings)));

        foreach (var type in types)
        {
            var componentType = (
                    type.GetProperties()
                    .FirstOrDefault(a => a.Name == nameof(IComponentSettings.Type))
                    ?.GetValue(Activator.CreateInstance(type))
                ) as ComponentType? ?? ComponentType.Undefined;

            _dict.Add(componentType, type);
        }
    }
}
