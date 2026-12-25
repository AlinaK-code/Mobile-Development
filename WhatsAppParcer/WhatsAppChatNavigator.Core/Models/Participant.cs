namespace WhatsAppChatNavigator.Core.Models;

public sealed class Participant
{
    public string Identifier { get; init; } = "";       // номер или имя — ключ группировки
    public string PrimaryName { get; set; } = "";      // первое/наиболее частое имя
    public string? PhoneNumber { get; init; }          // нормализованный номер, если найден
    public List<string> KnownNames { get; } = [];      // все встречавшиеся имена
    public int MessageCount { get; set; }
    public int AttachmentCount { get; set; }
    public DateTimeOffset FirstSeen { get; set; }
    public DateTimeOffset LastSeen { get; set; }

    public string DisplayName
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(PhoneNumber))
                parts.Add(PhoneNumber);
            foreach (var name in KnownNames)
                if (!string.IsNullOrWhiteSpace(name) && !parts.Contains(name))
                    parts.Add(name);

            return parts.Count > 0 ? string.Join(" / ", parts) : Identifier;
        }
    }

    public override string ToString() => $"{DisplayName} ({MessageCount})";
}