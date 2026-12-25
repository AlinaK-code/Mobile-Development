namespace WhatsAppChatNavigator.Core.Services;

public static class MediaFileFinder
{
    private static readonly Dictionary<string, string?> Cache =
        new(StringComparer.OrdinalIgnoreCase);

    public static string? FindFile(string rootFolder, string fileName)
    {
        var cacheKey = rootFolder + "|" + fileName;
        if (Cache.TryGetValue(cacheKey, out var cachedPath))
            return cachedPath;

        var directPath = Path.Combine(rootFolder, fileName);
        if (File.Exists(directPath))
        {
            Cache[cacheKey] = directPath;
            return directPath;
        }

        var justFileName = Path.GetFileName(fileName);
        foreach (var foundFile in Directory.EnumerateFiles(
                     rootFolder, justFileName, SearchOption.AllDirectories))
        {
            Cache[cacheKey] = foundFile;
            return foundFile;
        }

        Cache[cacheKey] = null;
        return null;
    }
}