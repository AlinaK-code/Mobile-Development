using System.Text.RegularExpressions;
using WhatsAppChatNavigator.Core.Models;
using WhatsAppChatNavigator.Core.Services;

namespace WhatsAppChatNavigator.Core.Parsing;

public sealed class ChatTxtFileParser : IChatParser
{
    private static readonly Regex MessageLineRegex = new(
        @"^\[(?<date>[^\]]+)\]\s(?<author>[^:]+?):\s?(?<text>.*)$",
        RegexOptions.Compiled);

    private static readonly Regex SystemLineRegex = new(
        @"^\[(?<date>[^\]]+)\]\s(?<text>.+)$",
        RegexOptions.Compiled);

    private static readonly Regex AttachmentRegex = new(
        @"<(?<kind>прикреплено|attached|медиа скрыто|media omitted):?\s*(?<file>[^>]+)?>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex LinkRegex = new(
        @"https?://[^\s<>]+",
        RegexOptions.Compiled);

    private static readonly Regex PollStartRegex = new(
        @"^ОПРОС\s*:",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex PollOptionRegex = new(
        @"^ОПЦИЯ\s*:\s*(?<text>.+?)\s*\((?<votes>\d+)[^)]*\)\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex ForwardedRegex = new(
        @"^(?:\[(?:Переслано|Forwarded)\]\s*)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly string[] SystemMessageMarkers =
    [
        "защищены сквозным шифрованием",
        "end-to-end encrypted",
        "Messages and calls are end-to-end encrypted",
        "Сообщения и звонки защищены сквозным шифрованием",
        "Группа создана контактом"
    ];

    public async Task<Chat> ParseAsync(string rootFolder, CancellationToken cancellationToken = default)
    {
        var chatTextFile = FindChatTextFile(rootFolder);

        var allLines = await File.ReadAllLinesAsync(chatTextFile, cancellationToken);
        var dateParser = ChatDateParser.DetectFromLines(allLines);

        var messages = new List<Message>();
        var participantsByKey = new Dictionary<string, Participant>(StringComparer.OrdinalIgnoreCase);
        var pendingMessage = new PendingMessageBuilder();

        foreach (var rawLine in allLines)
        {
            var line = RemoveInvisibleDirectionMarks(rawLine);

            if (string.IsNullOrWhiteSpace(line))
            {
                if (pendingMessage.HasAnyContent)
                    pendingMessage.Text += "\n";
                continue;
            }

            var messageMatch = MessageLineRegex.Match(line);
            if (messageMatch.Success)
            {
                FlushPendingMessage();

                var author = messageMatch.Groups["author"].Value.Trim();
                var text = messageMatch.Groups["text"].Value;
                var timestamp = dateParser.Parse(messageMatch.Groups["date"].Value);

                if (LooksLikeSystemMessage(author))
                {
                    var combined = string.IsNullOrWhiteSpace(text) ? author : $"{author}: {text}";
                    messages.Add(new Message
                    {
                        Index = messages.Count,
                        Timestamp = timestamp,
                        Author = "",
                        Text = combined,
                        IsSystem = true
                    });
                    continue;
                }

                if (LooksLikeSystemMessage(text))
                {
                    messages.Add(new Message
                    {
                        Index = messages.Count,
                        Timestamp = timestamp,
                        Author = "",
                        Text = text,
                        IsSystem = true
                    });
                    continue;
                }

                pendingMessage = new PendingMessageBuilder
                {
                    RawDate = messageMatch.Groups["date"].Value,
                    Author = author,
                    Text = text
                };
                continue;
            }

            var systemMatch = SystemLineRegex.Match(line);
            if (systemMatch.Success)
            {
                FlushPendingMessage();
                messages.Add(new Message
                {
                    Index = messages.Count,
                    Timestamp = dateParser.Parse(systemMatch.Groups["date"].Value),
                    Author = "",
                    Text = systemMatch.Groups["text"].Value,
                    IsSystem = true
                });
                continue;
            }

            if (pendingMessage.HasAnyContent)
                pendingMessage.Text += "\n" + line;
            else
                pendingMessage.Text = line;
        }

        FlushPendingMessage();

        return new Chat
        {
            Info = new ChatExportInfo
            {
                RootFolder = rootFolder,
                TxtFilePath = chatTextFile,
                ChatName = Path.GetFileName(rootFolder.TrimEnd(Path.DirectorySeparatorChar)),
                MessageCount = messages.Count,
                ParticipantCount = participantsByKey.Count
            },
            Messages = messages,
            Participants = participantsByKey.Values
                .OrderByDescending(participant => participant.MessageCount)
                .ToList()
        };

        void FlushPendingMessage()
        {
            if (!pendingMessage.HasAnyContent)
                return;

            var timestamp = dateParser.Parse(pendingMessage.RawDate);
            var rawText = pendingMessage.Text;

            var isForwarded = ForwardedRegex.IsMatch(rawText);
            var textWithoutForwarded = ForwardedRegex.Replace(rawText, "");

            var attachments = ExtractAttachments(rootFolder, textWithoutForwarded);
            var cleanText = AttachmentRegex.Replace(textWithoutForwarded, "").Trim();
            var poll = TryParsePoll(cleanText);
            var links = LinkRegex.Matches(cleanText)
                .Select(match => match.Value)
                .Distinct()
                .ToList();

            messages.Add(new Message
            {
                Index = messages.Count,
                Timestamp = timestamp,
                Author = pendingMessage.Author,
                Text = cleanText,
                IsSystem = false,
                IsForwarded = isForwarded,
                Attachments = attachments,
                Links = links,
                Poll = poll
            });

            RegisterParticipant(timestamp, pendingMessage.Author, attachments.Count);
            pendingMessage = new PendingMessageBuilder();
        }

        void RegisterParticipant(DateTimeOffset timestamp, string author, int attachmentCount)
        {
            if (string.IsNullOrWhiteSpace(author))
                return;

            var (key, phoneNumber, nameForDisplay) = NormalizeAuthor(author);

            if (!participantsByKey.TryGetValue(key, out var participant))
            {
                participant = new Participant
                {
                    Identifier = key,
                    PhoneNumber = phoneNumber,
                    PrimaryName = nameForDisplay,
                    FirstSeen = timestamp,
                    LastSeen = timestamp
                };
                participantsByKey[key] = participant;
            }

            if (!string.IsNullOrWhiteSpace(nameForDisplay) &&
                !participant.KnownNames.Contains(nameForDisplay))
            {
                participant.KnownNames.Add(nameForDisplay);
            }

            participant.MessageCount++;
            participant.AttachmentCount += attachmentCount;
            if (timestamp > participant.LastSeen)
                participant.LastSeen = timestamp;
            if (timestamp < participant.FirstSeen)
                participant.FirstSeen = timestamp;
        }
    }

    private static Poll? TryParsePoll(string messageText)
    {
        if (string.IsNullOrWhiteSpace(messageText))
            return null;

        var lines = messageText.Replace("\r", "").Split('\n');
        if (lines.Length == 0)
            return null;

        var firstLine = lines[0].Trim();
        if (!PollStartRegex.IsMatch(firstLine))
            return null;

        var questionParts = new List<string>();
        var options = new List<PollOption>();

        var afterColon = PollStartRegex.Replace(firstLine, "").Trim();
        if (!string.IsNullOrEmpty(afterColon))
            questionParts.Add(afterColon);

        for (var i = 1; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            var optionMatch = PollOptionRegex.Match(line);
            if (optionMatch.Success)
            {
                options.Add(new PollOption
                {
                    Text = optionMatch.Groups["text"].Value.Trim(),
                    VoteCount = int.Parse(optionMatch.Groups["votes"].Value)
                });
            }
            else if (options.Count == 0)
            {
                questionParts.Add(line);
            }
        }

        if (options.Count == 0)
            return null;

        return new Poll
        {
            Question = string.Join(" ", questionParts).Trim(),
            Options = options
        };
    }

    private static string RemoveInvisibleDirectionMarks(string line)
    {
        return line
            .Replace("\u200E", "")
            .Replace("\u200F", "")
            .Replace("\u202A", "")
            .Replace("\u202B", "")
            .Replace("\u202C", "")
            .Replace("\u202D", "")
            .Replace("\u202E", "")
            .Replace("\u2066", "")
            .Replace("\u2067", "")
            .Replace("\u2068", "")
            .Replace("\u2069", "");
    }

    private static bool LooksLikePhoneNumber(string text)
    {
        var digits = 0;
        foreach (var c in text)
        {
            if (char.IsDigit(c))
            {
                digits++;
            }
            else if (c == '+' || c == '-' || c == '‑' || c == '–' || c == '—' ||
                     c == '(' || c == ')' || char.IsWhiteSpace(c))
            {
                continue;
            }
            else
            {
                return false;
            }
        }
        return digits >= 7;
    }

    private static (string Key, string? PhoneNumber, string NameForDisplay) NormalizeAuthor(string author)
    {
        var trimmed = author.Trim();

        if (LooksLikePhoneNumber(trimmed))
        {
            var normalizedPhone = NormalizePhone(trimmed);
            return (normalizedPhone, normalizedPhone, "");
        }

        return (trimmed, null, trimmed);
    }

    private static string NormalizePhone(string raw)
    {
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        return raw.TrimStart().StartsWith('+') ? "+" + digits : digits;
    }

    private static bool LooksLikeSystemMessage(string text)
    {
        foreach (var marker in SystemMessageMarkers)
        {
            if (text.Contains(marker, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static string FindChatTextFile(string rootFolder)
    {
        if (!Directory.Exists(rootFolder))
            throw new DirectoryNotFoundException($"Папка не найдена: {rootFolder}");

        var namedChatFile = Directory
            .GetFiles(rootFolder, "_chat*.txt", SearchOption.TopDirectoryOnly)
            .FirstOrDefault();

        if (namedChatFile is not null)
            return namedChatFile;

        var anyTextFile = Directory
            .GetFiles(rootFolder, "*.txt", SearchOption.TopDirectoryOnly)
            .FirstOrDefault();

        if (anyTextFile is not null)
            return anyTextFile;

        throw new FileNotFoundException($"В папке нет файла _chat.txt: {rootFolder}");
    }

    private static IReadOnlyList<Attachment> ExtractAttachments(string rootFolder, string messageText)
    {
        var attachments = new List<Attachment>();

        foreach (Match match in AttachmentRegex.Matches(messageText))
        {
            var fileGroup = match.Groups["file"];
            if (!fileGroup.Success)
                continue;

            var fileName = fileGroup.Value.Trim();
            if (string.IsNullOrEmpty(fileName))
                continue;

            var fullPath = MediaFileFinder.FindFile(rootFolder, fileName);

            attachments.Add(new Attachment
            {
                FileName = fileName,
                FullPath = fullPath,
                Kind = ClassifyAttachmentKind(fileName),
                SizeBytes = fullPath is not null && File.Exists(fullPath)
                    ? new FileInfo(fullPath).Length
                    : null,
                FileExists = fullPath is not null && File.Exists(fullPath)
            });
        }

        return attachments;
    }

    private static AttachmentKind ClassifyAttachmentKind(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (fileName.Contains("STICKER", StringComparison.OrdinalIgnoreCase))
            return AttachmentKind.Sticker;

        return extension switch
        {
            ".jpg" or ".jpeg" or ".png" or ".webp" or ".gif" => AttachmentKind.Image,
            ".mp4" or ".mov" or ".mkv" or ".3gp" => AttachmentKind.Video,
            ".mp3" or ".m4a" or ".wav" or ".ogg" or ".opus" => AttachmentKind.Audio,
            ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".txt" or ".zip"
                => AttachmentKind.Document,
            _ => AttachmentKind.Other
        };
    }

    private sealed class PendingMessageBuilder
    {
        public string RawDate { get; set; } = "";
        public string Author { get; set; } = "";
        public string Text { get; set; } = "";
        public bool HasAnyContent =>
            !string.IsNullOrEmpty(RawDate) ||
            !string.IsNullOrEmpty(Author) ||
            !string.IsNullOrEmpty(Text);
    }
}