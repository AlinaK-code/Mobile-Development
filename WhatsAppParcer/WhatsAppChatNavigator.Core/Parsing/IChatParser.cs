using WhatsAppChatNavigator.Core.Models;

namespace WhatsAppChatNavigator.Core.Parsing;

public interface IChatParser
{
    Task<Chat> ParseAsync(string rootFolder, CancellationToken cancellationToken = default);
}