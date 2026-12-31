using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BossAIChoice.Core;

/// <summary>
/// Reads which bosses have an AI from an add-on. An id that nobody knows stays, because its add-on can come back. Anything that is
/// not an id for a boss is left out: an error would make the game delete the file.
/// </summary>
internal sealed class AddedConverter : JsonConverter
{
    public override bool CanWrite => false;

    public override bool CanConvert(Type type) => type == typeof(Dictionary<string, string>);

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();

    // Never null: the game's rules skip that, and then what was there before would stay.
    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        var entries = JToken.Load(reader) is JObject read ? read.Properties() : [];
        return entries.Where(entry => entry.Value.Type == JTokenType.String && Array.Exists(BossTable.All, group => group.Key == entry.Name))
            .ToDictionary(entry => entry.Name, entry => (string)entry.Value);
    }
}
