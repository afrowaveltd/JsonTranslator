using System.Text.Json;
using System.Text.Json.Serialization;

namespace JsonTranslator.Helpers;

internal static class TranslationJson
{
    internal static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
