using System.Text.Json;
using System.Text.Json.Serialization;
using JoyleeBook.Analytics.Api.Common;
using JoyleeBook.Analytics.Api.Entities;

namespace JoyleeBook.Analytics.Api.Messaging;

/// <summary>
/// Hợp đồng <c>interaction.recorded.v1</c>. <see cref="EventId"/> giữ nguyên khi giao lại để consumer bỏ qua bản trùng.
/// </summary>
public sealed record InteractionRecordedMessage(
    Guid EventId,
    string Type,
    int Version,
    DateTime OccurredAt,
    InteractionRecordedData Data)
{
    public const string EventType = "interaction.recorded";
    public const int CurrentVersion = 1;

    public static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static InteractionRecordedMessage Create(Guid eventId, DateTime occurredAt, InteractionRecordedData data) =>
        new(eventId, EventType, CurrentVersion, occurredAt, data);

    /// <summary>
    /// Trả null khi body không đúng hợp đồng v1, kể cả khi dữ liệu vượt ràng buộc cột database; consumer chuyển message
    /// đó sang dead-letter thay vì để nó làm hỏng cả lô ghi.
    /// </summary>
    public static InteractionRecordedMessage? TryDeserialize(ReadOnlySpan<byte> body)
    {
        try
        {
            var message = JsonSerializer.Deserialize<InteractionRecordedMessage>(body, SerializerOptions);
            return message is { Type: EventType, Version: CurrentVersion, Data: not null }
                && message.EventId != Guid.Empty
                && Enum.IsDefined(message.Data.Kind)
                && InteractionTarget.IsValid(message.Data.Target)
                ? message
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

public sealed record InteractionRecordedData(
    InteractionType Kind,
    string Target,
    Guid? SeriesId,
    Guid? ChapterId,
    Guid? UserId);
