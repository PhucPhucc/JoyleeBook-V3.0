using System.Text.Json.Serialization;

namespace JoyleeBook.Web.Shared.Models.Common;

public sealed class ODataPage<T>
{
    [JsonPropertyName("value")]
    public List<T> Value { get; init; } = [];

    [JsonPropertyName("@odata.count")]
    public long? Count { get; init; }
}
