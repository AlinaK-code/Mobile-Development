using System;
using System.Collections.Generic;
using System.Linq;
using WhatsAppChatNavigator.Core.Models;

namespace WhatsAppChatNavigator.Core.Services;

public sealed class NavigationService
{
    private readonly Chat chat;

    public NavigationService(Chat chat)
    {
        this.chat = chat;
    }

    public int FindFirstIndexOnOrAfter(DateTimeOffset date)
    {
        for (var i = 0; i < chat.Messages.Count; i++)
        {
            if (chat.Messages[i].Timestamp >= date)
                return i;
        }
        return -1;
    }

    public int FindLastIndexOnOrBefore(DateTimeOffset date)
    {
        for (var i = chat.Messages.Count - 1; i >= 0; i--)
        {
            if (chat.Messages[i].Timestamp <= date)
                return i;
        }
        return -1;
    }

    public IReadOnlyList<MonthSummary> GetMonthSummaries()
    {
        return chat.Messages
            .GroupBy(message => (message.Timestamp.Year, message.Timestamp.Month))
            .OrderBy(group => group.Key.Year)
            .ThenBy(group => group.Key.Month)
            .Select(group => new MonthSummary(group.Key.Year, group.Key.Month, group.Count()))
            .ToList();
    }

    public int FindNextMessageWithMedia(int currentIndex, int direction)
    {
        var index = currentIndex + direction;
        while (index >= 0 && index < chat.Messages.Count)
        {
            if (chat.Messages[index].Attachments.Count > 0)
                return index;
            index += direction;
        }
        return currentIndex;
    }
}

public sealed record MonthSummary(int Year, int Month, int MessageCount)
{
    public string DisplayName => $"{Month:00}.{Year} ({MessageCount})";
}