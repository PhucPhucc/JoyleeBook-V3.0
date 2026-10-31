namespace JoyleeBook.Analytics.Api.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string VirtualHost { get; set; } = "/";

    /// <summary>Số message tối đa consumer giữ chưa ack; cũng là kích thước lô ghi database.</summary>
    public ushort PrefetchCount { get; set; } = 100;

    /// <summary>Thời gian chờ gom thêm message trước khi ghi một lô chưa đầy.</summary>
    public int BatchWindowMilliseconds { get; set; } = 1000;
}
