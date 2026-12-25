namespace WhatsAppChatNavigator.Core.Settings;

public sealed class SessionState
{
    public string? LastFolder { get; set; }
    public int LastMessageIndex { get; set; }
    public string? LastSearchText { get; set; }
    public DateTimeOffset SavedAt { get; set; }
}