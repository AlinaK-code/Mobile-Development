namespace WhatsAppChatNavigator.Core.Settings;

public sealed class AppSettings
{
    public string Theme { get; set; } = "Dark";
    public string BackgroundColor { get; set; } = "#0B141A";
    public string IncomingBubbleColor { get; set; } = "#202C33";
    public string OutgoingBubbleColor { get; set; } = "#005C4B";
    public string TextColor { get; set; } = "#E9EDEF";
    public int FontSize { get; set; } = 14;
    public bool ShowAvatars { get; set; } = true;
    public bool GroupByDay { get; set; } = true;
    public int ThumbnailSize { get; set; } = 160;
}