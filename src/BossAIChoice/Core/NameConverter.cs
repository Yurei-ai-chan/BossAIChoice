using System;
using Newtonsoft.Json;

namespace BossAIChoice.Core;

/// <summary>
/// Saves an option by its name. The game would save its number, and then a new option in the middle turns a saved choice into
/// another one. Anything that is not a name we know becomes the first option: an error would make the game delete the file.
/// </summary>
internal sealed class NameConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type.IsEnum;

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => writer.WriteValue(value.ToString());

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.String && Array.IndexOf(Enum.GetNames(type), (string)reader.Value) >= 0)
            return Enum.Parse(type, (string)reader.Value);
        reader.Skip();
        return Enum.ToObject(type, 0);
    }
}
