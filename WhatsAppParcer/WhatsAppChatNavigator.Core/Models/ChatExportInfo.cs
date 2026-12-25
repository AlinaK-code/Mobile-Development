namespace WhatsAppChatNavigator.Core.Models;

public sealed class ChatExportInfo
{
    public string RootFolder { get; init; } = "";
    public string ChatName { get; init; } = "";
    public string TxtFilePath { get; init; } = "";
    public int MessageCount { get; init; }
    public int ParticipantCount { get; init; }
}