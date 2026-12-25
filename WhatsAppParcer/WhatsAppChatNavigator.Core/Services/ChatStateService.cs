using System.Text.Json;
using WhatsAppChatNavigator.Core.Models;

namespace WhatsAppChatNavigator.Core.Services;

public sealed class ChatStateService
{
    private readonly string storagePath;
    private readonly Dictionary<string, ChatUserState> states;

    public ChatStateService(string? storagePath = null)
    {
        this.storagePath = storagePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WhatsAppChatNavigator",
            "chat-state.json");

        states = Load();
    }

    public ChatUserState GetOrCreate(string chatKey)
    {
        if (!states.TryGetValue(chatKey, out var state))
        {
            state = new ChatUserState { ChatKey = chatKey };
            states[chatKey] = state;
        }
        return state;
    }

    public void Save()
    {
        var dir = Path.GetDirectoryName(storagePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var dto = states.Values.Select(s => new ChatStateDto
        {
            ChatKey = s.ChatKey,
            FavoriteIndices = s.FavoriteIndices.ToList(),
            HiddenIndices = s.HiddenIndices.ToList()
        }).ToList();

        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(storagePath, json);
    }

    private Dictionary<string, ChatUserState> Load()
    {
        if (!File.Exists(storagePath))
            return new Dictionary<string, ChatUserState>();

        try
        {
            var json = File.ReadAllText(storagePath);
            var dto = JsonSerializer.Deserialize<List<ChatStateDto>>(json) ?? new();
            return dto.ToDictionary(
                d => d.ChatKey,
                d =>
                {
                    var s = new ChatUserState { ChatKey = d.ChatKey };
                    foreach (var i in d.FavoriteIndices) s.FavoriteIndices.Add(i);
                    foreach (var i in d.HiddenIndices) s.HiddenIndices.Add(i);
                    return s;
                });
        }
        catch
        {
            return new Dictionary<string, ChatUserState>();
        }
    }

    private sealed class ChatStateDto
    {
        public string ChatKey { get; set; } = "";
        public List<int> FavoriteIndices { get; set; } = new();
        public List<int> HiddenIndices { get; set; } = new();
    }
}