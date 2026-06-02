using AbstractPlatform.FormEngine.Data.Converters.Shared;
using AbstractPlatform.FormEngine.Data.Entities.Contracts;
using AbstractPlatform.FormEngine.Data.Enums;
using AbstractPlatform.FormEngine.Data.Extensions;
using AbstractPlatform.FormEngine.Data.Models.Values;
using AbstractPlatform.FormEngine.Data.Models.Values.Abstract;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AbstractPlatform.FormEngine.Data.Converters.Newtonsoft;

public sealed class BaseValueModelConverter : JsonConverter<BaseValueModel>
{
    public override BaseValueModel ReadJson(JsonReader reader, Type objectType, BaseValueModel existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        var jsonObject = JObject.Load(reader);
        var typeString = jsonObject[ValueFieldNames.Type].ToString();
        var valueTypeString = jsonObject[ValueFieldNames.ValueType]?.ToString();

        if (string.IsNullOrEmpty(typeString))
        {
            throw new JsonException();
        }
        var componentType = typeString.GetValueByMemberValue<ComponentType>();
        var valueType = valueTypeString?.GetValueByMemberValue<ValueTypeEnum>();
        object component;
        if (componentType == ComponentType.Section)
        {
            component = new SectionValueModel();
        }
        else if (componentType == ComponentType.Group)
        {
            component = new GroupValueModel();
        }
        else if (componentType == ComponentType.InputTable)
        {
            component = new TableValueModel();
        }
        else
        {
            component = serializer.Deserialize(jsonObject.CreateReader(), typeof(IValueModel));
        }
        if (valueType == ValueTypeEnum.Undefined || !valueType.HasValue)
        {
            serializer.Populate(jsonObject.CreateReader(), component);
        }

        return (BaseValueModel)component;
    }

    public override void WriteJson(JsonWriter writer, BaseValueModel value, JsonSerializer serializer)
    {
        if (value is IValueModel valueModel)
        {
            var valueModelConverter = new IValueModelConverter();
            valueModelConverter.WriteJson(writer, valueModel, serializer);
            return;
        }

        JObject jsonObject = new JObject
        {
            { ValueFieldNames.SysName, value.SysName },
            { ValueFieldNames.Type, value.Type.ToEnumMemberAttrValue() }
        };

        if (value.Type == ComponentType.Section && value is SectionValueModel sectionModel)
        {
            jsonObject.Add("percent", JToken.FromObject(sectionModel.Percent, serializer));
            jsonObject.Add("values", JArray.FromObject(sectionModel.Values, serializer));
        }
        else if (value.Type == ComponentType.Group && value is GroupValueModel groupModel)
        {
            jsonObject.Add("values", JArray.FromObject(groupModel.Values, serializer));
        }
        else if (value.Type == ComponentType.InputTable && value is TableValueModel tableModel)
        {
            jsonObject.Add("data", JArray.FromObject(tableModel.Data, serializer));
            jsonObject.Add("totals", JArray.FromObject(tableModel.Totals, serializer));
        }
        else
        {
            serializer.Serialize(writer, value, value.GetType());
        }

        jsonObject.WriteTo(writer);
    }
}
