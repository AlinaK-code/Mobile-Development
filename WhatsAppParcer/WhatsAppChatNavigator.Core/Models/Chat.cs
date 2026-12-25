namespace WhatsAppChatNavigator.Core.Models;

public sealed class Chat
{
    public ChatExportInfo Info { get; init; } = new();
    public IReadOnlyList<Message> Messages { get; init; } = [];
    public IReadOnlyList<Participant> Participants { get; init; } = [];
}