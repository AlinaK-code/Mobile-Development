namespace WhatsAppChatNavigator.Core.Models;

public sealed class ChatUserState
{
    public string ChatKey { get; init; } = "";
    public HashSet<int> FavoriteIndices { get; } = new();
    public HashSet<int> HiddenIndices { get; } = new();
}