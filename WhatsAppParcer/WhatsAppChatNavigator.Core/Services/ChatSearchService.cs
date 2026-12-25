using WhatsAppChatNavigator.Core.Models;

namespace WhatsAppChatNavigator.Core.Services;

public sealed record ChatSearchQuery(
    string? Text = null,
    string? Author = null,
    AttachmentKind? AttachmentKind = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    bool OnlyWithAttachments = false,
    bool OnlyWithLinks = false);

public sealed class ChatSearchService
{
    private readonly Chat chat;

    public ChatSearchService(Chat chat)
    {
        this.chat = chat;
    }

    public IReadOnlyList<Message> Search(ChatSearchQuery query)
    {
        IEnumerable<Message> result = chat.Messages;

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            result = result.Where(message =>
                message.Text.Contains(query.Text, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query.Author))
        {
            result = result.Where(message =>
                string.Equals(message.Author, query.Author, StringComparison.OrdinalIgnoreCase));
        }

        if (query.AttachmentKind is not null)
        {
            result = result.Where(message =>
                message.Attachments.Any(attachment => attachment.Kind == query.AttachmentKind));
        }

        if (query.FromDate is not null)
            result = result.Where(message => message.Timestamp >= query.FromDate);

        if (query.ToDate is not null)
            result = result.Where(message => message.Timestamp <= query.ToDate);

        if (query.OnlyWithAttachments)
            result = result.Where(message => message.Attachments.Count > 0);

        if (query.OnlyWithLinks)
            result = result.Where(message => message.Links.Count > 0);

        return result.ToList();
    }

    public IReadOnlyList<Message> MessagesWithMedia(AttachmentKind? kind = null)
    {
        return chat.Messages
            .Where(message => message.Attachments.Count > 0)
            .Where(message => kind is null ||
                message.Attachments.Any(attachment => attachment.Kind == kind))
            .ToList();
    }
}