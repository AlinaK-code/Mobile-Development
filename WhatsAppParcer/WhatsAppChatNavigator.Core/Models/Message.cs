namespace WhatsAppChatNavigator.Core.Models;

public sealed class Message
{
    public int Index { get; init; }
    public bool IsFavorite { get; set; }
    public DateTimeOffset Timestamp { get; init; }
    public string Author { get; init; } = "";
    public string Text { get; init; } = "";
    public bool IsSystem { get; init; }
    public bool IsForwarded { get; init; }
    public IReadOnlyList<Attachment> Attachments { get; init; } = [];
    public IReadOnlyList<string> Links { get; init; } = [];
    public Poll? Poll { get; init; }
    public bool HasPoll => Poll is not null;
}