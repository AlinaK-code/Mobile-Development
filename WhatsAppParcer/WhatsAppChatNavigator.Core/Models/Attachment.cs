namespace WhatsAppChatNavigator.Core.Models;

public sealed class Attachment
{
    public string FileName { get; init; } = "";
    public string? FullPath { get; init; }
    public AttachmentKind Kind { get; init; }
    public long? SizeBytes { get; init; }
    public bool FileExists { get; init; }
}