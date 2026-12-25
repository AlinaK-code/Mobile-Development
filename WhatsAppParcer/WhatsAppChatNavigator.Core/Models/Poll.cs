namespace WhatsAppChatNavigator.Core.Models;

public sealed class Poll
{
    public string Question { get; init; } = "";
    public IReadOnlyList<PollOption> Options { get; init; } = [];
    public int TotalVotes => Options.Sum(option => option.VoteCount);
}