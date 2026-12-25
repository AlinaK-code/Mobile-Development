using System.CommandLine;
using System.Text;
using WhatsAppChatNavigator.Core.Models;
using WhatsAppChatNavigator.Core.Parsing;
using WhatsAppChatNavigator.Core.Services;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var rootCommand = new RootCommand(
    "Навигатор по экспортированному чату WhatsApp. " +
    "Пример: wa-chat --folder \"C:\\Export\\Chat\" --stats --list");

var folderOption = new Option<string>(
    "--folder",
    "Папка с экспортом чата, .txt-файл или .zip-архив")
{ IsRequired = true };

var searchOption = new Option<string?>(
    "--search",
    "Поиск по тексту сообщения");

var authorOption = new Option<string?>(
    "--author",
    "Фильтр по автору (имя или номер)");

var kindOption = new Option<string?>(
    "--kind",
    "Тип вложения: image|video|audio|voice|sticker|document|other");

var fromOption = new Option<DateTime?>(
    "--from",
    "Начиная с даты (yyyy-MM-dd)");

var toOption = new Option<DateTime?>(
    "--to",
    "По дату (yyyy-MM-dd)");

var statsOption = new Option<bool>(
    "--stats",
    "Показать статистику по участникам");

var filterOption = new Option<string?>(
    "--filter",
    "Фильтр: attachments (только с вложениями), links (только со ссылками)");

rootCommand.AddOption(folderOption);
rootCommand.AddOption(searchOption);
rootCommand.AddOption(authorOption);
rootCommand.AddOption(kindOption);
rootCommand.AddOption(fromOption);
rootCommand.AddOption(toOption);
rootCommand.AddOption(statsOption);
rootCommand.AddOption(filterOption);

rootCommand.SetHandler(async (
    string folder,
    string? search,
    string? author,
    string? kind,
    DateTime? from,
    DateTime? to,
    bool stats,
    string? filter) =>
{
    try
    {
        // Принимаем папку, .txt или .zip
        if (!Directory.Exists(folder) && !File.Exists(folder))
        {
            Console.Error.WriteLine($"Путь не найден: {folder}");
            Environment.ExitCode = 1;
            return;
        }

        // Если передан .txt — берём его родительскую папку,
        // если .zip — передаём файл как есть (парсер умеет читать zip),
        // если папка — передаём папку.
        string parseTarget;
        if (Directory.Exists(folder))
        {
            parseTarget = folder;
        }
        else
        {
            var ext = Path.GetExtension(folder).ToLowerInvariant();
            parseTarget = ext == ".txt"
                ? Path.GetDirectoryName(folder)!
                : folder; // .zip и прочее — как есть
        }

        var parser = new ChatTxtFileParser();
        var chat = await parser.ParseAsync(parseTarget);

        Console.WriteLine($"Чат: {chat.Info.ChatName}");
        Console.WriteLine($"Файл: {chat.Info.TxtFilePath}");
        Console.WriteLine($"Сообщений: {chat.Info.MessageCount}, участников: {chat.Info.ParticipantCount}");

        if (stats)
        {
            Console.WriteLine();
            Console.WriteLine("Участники:");
            foreach (var participant in chat.Participants)
            {
                Console.WriteLine(
                    $"  {participant.DisplayName,-40} " +
                    $"{participant.MessageCount,6} сообщений, " +
                    $"{participant.AttachmentCount,5} вложений");
            }
        }

        AttachmentKind? attachmentKind = null;
        if (!string.IsNullOrWhiteSpace(kind))
        {
            if (!Enum.TryParse<AttachmentKind>(kind, true, out var parsedKind))
            {
                Console.Error.WriteLine($"Неизвестный тип вложения: {kind}");
                Environment.ExitCode = 2;
                return;
            }
            attachmentKind = parsedKind;
        }

        var onlyWithAttachments = string.Equals(filter, "attachments", StringComparison.OrdinalIgnoreCase);
        var onlyWithLinks = string.Equals(filter, "links", StringComparison.OrdinalIgnoreCase);

        var searchService = new ChatSearchService(chat);
        var query = new ChatSearchQuery(
            Text: search,
            Author: author,
            AttachmentKind: attachmentKind,
            FromDate: from,
            ToDate: to,
            OnlyWithAttachments: onlyWithAttachments,
            OnlyWithLinks: onlyWithLinks);

        var foundMessages = searchService.Search(query);

        Console.WriteLine();
        Console.WriteLine($"Найдено: {foundMessages.Count}");

        foreach (var message in foundMessages.Take(500))
        {
            var attachmentInfo = message.Attachments.Count > 0
                ? $" [+{message.Attachments.Count} вложений]"
                : "";
            var forwardedInfo = message.IsForwarded ? " [переслано]" : "";
            var pollInfo = message.HasPoll ? " [опрос]" : "";
            var textPreview = message.Text.Length > 100
                ? message.Text[..100].Replace("\n", " ") + "…"
                : message.Text.Replace("\n", " ");

            Console.WriteLine(
                $"[{message.Timestamp:dd.MM.yyyy HH:mm}] " +
                $"{message.Author}: {textPreview}{attachmentInfo}{forwardedInfo}{pollInfo}");
        }

        if (foundMessages.Count > 500)
        {
            Console.WriteLine($"... и ещё {foundMessages.Count - 500} сообщений");
        }
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"Ошибка: {exception.Message}");
        Environment.ExitCode = 1;
    }
},
folderOption,
searchOption,
authorOption,
kindOption,
fromOption,
toOption,
statsOption,
filterOption);

await rootCommand.InvokeAsync(args);

// "C:\Users\alina\source\repos\Mobile-Development\WhatsAppParcer\WhatsAppChatNavigator.Cli\bin\Debug\net10.0\wa-chat.exe" --folder "C:\Users\alina\Desktop\sausage\demo_chat.txt" --stats
// "C:\Users\alina\source\repos\Mobile-Development\WhatsAppParcer\WhatsAppChatNavigator.Cli\bin\Debug\net10.0\wa-chat.exe" --folder "C:\Users\alina\Desktop\sausage\demo_chat.txt" --author "Мира Листова" --search "Привет"