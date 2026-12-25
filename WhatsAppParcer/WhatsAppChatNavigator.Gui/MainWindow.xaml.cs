using Microsoft.Win32;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WhatsAppChatNavigator.Core.Models;
using WhatsAppChatNavigator.Core.Parsing;
using WhatsAppChatNavigator.Core.Services;
using WhatsAppChatNavigator.Core.Settings;

namespace WhatsAppChatNavigator.Gui;

public partial class MainWindow : Window
{
    private Chat? currentChat;
    private ChatSearchService? searchService;
    private NavigationService? navigationService;
    private readonly ChatStateService stateService = new();
    private ChatUserState? currentState;
    private string? currentSourceKey;

    public MainWindow()
    {
        InitializeComponent();
        Closing += (_, _) =>
        {
            stateService.Save();
            SaveSessionState();
        };
    }

    private async void ChooseArchiveOrTxtButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите архив (.zip) или файл _chat.txt",
            Filter = "Архив или текст чата (*.zip;*.txt)|*.zip;*.txt|Архивы (*.zip)|*.zip|Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var selectedPath = dialog.FileName;
            var extension = Path.GetExtension(selectedPath).ToLowerInvariant();

            currentSourceKey = Path.GetFullPath(selectedPath).ToLowerInvariant();

            string folderToLoad;
            if (extension == ".txt")
            {
                folderToLoad = Path.GetDirectoryName(selectedPath)
                               ?? throw new InvalidOperationException("Не удалось определить папку файла");
            }
            else
            {
                folderToLoad = ExtractArchiveToTempFolder(selectedPath);
            }

            await LoadChatAsync(folderToLoad);
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Не удалось открыть файл:\n{exception.Message}",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string ExtractArchiveToTempFolder(string archivePath)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "WhatsAppChatNavigator");
        var folderName = Path.GetFileNameWithoutExtension(archivePath)
                         + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var targetFolder = Path.Combine(tempRoot, folderName);

        if (Directory.Exists(targetFolder))
            Directory.Delete(targetFolder, recursive: true);

        Directory.CreateDirectory(targetFolder);
        ZipFile.ExtractToDirectory(archivePath, targetFolder);

        var entries = Directory.GetFileSystemEntries(targetFolder);
        if (entries.Length == 1 && Directory.Exists(entries[0]))
            return entries[0];

        return targetFolder;
    }

    private async Task LoadChatAsync(string folder)
    {
        try
        {
            var parser = new ChatTxtFileParser();
            currentChat = await parser.ParseAsync(folder);
            searchService = new ChatSearchService(currentChat);
            navigationService = new NavigationService(currentChat);

            var chatKey = currentSourceKey ?? BuildChatKey(currentChat);
            currentState = stateService.GetOrCreate(chatKey);
            SyncFavoritesToMessages();

            ParticipantsListBox.ItemsSource = currentChat.Participants;
            MediaListBox.ItemsSource = searchService.MessagesWithMedia();

            ApplyFilters();
            RefreshSidePanels();

            Title = $"Навигатор по чату WhatsApp — {currentChat.Info.ChatName} " +
                    $"({currentChat.Info.MessageCount} сообщений)";
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Не удалось загрузить чат:\n{exception.Message}",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string BuildChatKey(Chat chat)
    {
        var chatName = chat.Info.ChatName ?? "";
        var txtFileName = Path.GetFileName(chat.Info.TxtFilePath);
        return $"{chatName}|{txtFileName}".ToLowerInvariant();
    }

    private void SyncFavoritesToMessages()
    {
        if (currentChat is null || currentState is null)
            return;

        foreach (var message in currentChat.Messages)
        {
            message.IsFavorite = currentState.FavoriteIndices.Contains(message.Index);
        }
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilters();
    }

    private void ParticipantsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        if (currentChat is null || searchService is null)
            return;

        var searchText = SearchTextBox.Text;
        var selectedParticipant = ParticipantsListBox.SelectedItem as Participant;
        var selectedAuthorKey = selectedParticipant?.Identifier;

        var query = new ChatSearchQuery(Text: searchText, Author: selectedAuthorKey);
        IReadOnlyList<Message> found = searchService.Search(query);

        if (currentState is not null && currentState.HiddenIndices.Count > 0)
        {
            found = found.Where(m => !currentState.HiddenIndices.Contains(m.Index)).ToList();
        }

        MessagesListBox.ItemsSource = found;
    }

    private void MediaListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MediaListBox.SelectedItem is Message message)
        {
            var target = MessagesListBox.Items.OfType<Message>()
                .FirstOrDefault(m => m.Index == message.Index);
            if (target is not null)
            {
                MessagesListBox.SelectedItem = target;
                MessagesListBox.ScrollIntoView(target);
            }
        }
    }

    private void MessagesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
    }

    private void AddToFavoritesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem || menuItem.DataContext is not Message message)
            return;
        if (currentState is null)
            return;

        currentState.FavoriteIndices.Add(message.Index);
        message.IsFavorite = true;
        stateService.Save();
        RefreshSidePanels();
        MessagesListBox.Items.Refresh();
    }

    private void HideMessageMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem || menuItem.DataContext is not Message message)
            return;
        if (currentState is null)
            return;

        currentState.HiddenIndices.Add(message.Index);
        stateService.Save();
        RefreshSidePanels();
        ApplyFilters();
    }

    private void RemoveFromFavoritesMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem || menuItem.DataContext is not Message message)
            return;
        if (currentState is null)
            return;

        currentState.FavoriteIndices.Remove(message.Index);
        message.IsFavorite = false;
        stateService.Save();
        RefreshSidePanels();
        MessagesListBox.Items.Refresh();
    }

    private void ShowHiddenMessageMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem menuItem || menuItem.DataContext is not Message message)
            return;
        if (currentState is null)
            return;

        currentState.HiddenIndices.Remove(message.Index);
        stateService.Save();
        RefreshSidePanels();
        ApplyFilters();
    }

    private void FavoritesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FavoritesListBox.SelectedItem is Message message)
        {
            var target = MessagesListBox.Items.OfType<Message>()
                .FirstOrDefault(m => m.Index == message.Index);
            if (target is not null)
            {
                MessagesListBox.SelectedItem = target;
                MessagesListBox.ScrollIntoView(target);
            }
        }
    }

    private void HiddenListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (HiddenListBox.SelectedItem is Message message)
        {
            var target = MessagesListBox.Items.OfType<Message>()
                .FirstOrDefault(m => m.Index == message.Index);
            if (target is not null)
            {
                MessagesListBox.SelectedItem = target;
                MessagesListBox.ScrollIntoView(target);
            }
        }
    }

    private void RefreshSidePanels()
    {
        if (currentChat is null || currentState is null)
            return;

        FavoritesListBox.ItemsSource = currentChat.Messages
            .Where(m => currentState.FavoriteIndices.Contains(m.Index))
            .ToList();

        HiddenListBox.ItemsSource = currentChat.Messages
            .Where(m => currentState.HiddenIndices.Contains(m.Index))
            .ToList();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        switch (e.Key)
        {
            case Key.F1:
                ShowHelp();
                e.Handled = true;
                break;

            case Key.F3:
                SearchTextBox.Focus();
                e.Handled = true;
                break;

            case Key.Home when currentChat is not null:
                MessagesListBox.SelectedIndex = 0;
                MessagesListBox.ScrollIntoView(MessagesListBox.SelectedItem);
                e.Handled = true;
                break;

            case Key.End when currentChat is not null:
                MessagesListBox.SelectedIndex = currentChat.Messages.Count - 1;
                MessagesListBox.ScrollIntoView(MessagesListBox.SelectedItem);
                e.Handled = true;
                break;

            case Key.PageDown:
                JumpMessage(+20);
                e.Handled = true;
                break;

            case Key.PageUp:
                JumpMessage(-20);
                e.Handled = true;
                break;

            case Key.Right when navigationService is not null && currentChat is not null:
                JumpToMedia(+1);
                e.Handled = true;
                break;

            case Key.Left when navigationService is not null && currentChat is not null:
                JumpToMedia(-1);
                e.Handled = true;
                break;
        }
    }

    private void ShowHelp()
    {
        MessageBox.Show(
            "Нажмите «Выбрать архив или файл чата» и укажите .zip или _chat.txt.\n\n" +
            "Поддерживается форматирование WhatsApp:\n" +
            "*жирный*, _курсив_, ~зачёркнутый~, ```моноширинный```.\n\n" +
            "Правая кнопка мыши по сообщению — добавить в избранное или скрыть.\n" +
            "В разделах «Избранное» и «Скрытые» правая кнопка мыши — убрать из списка.\n\n" +
            "Горячие клавиши:\n" +
            "F1 — справка\n" +
            "F3 — фокус на поиск\n" +
            "Home / End — первое / последнее сообщение\n" +
            "PageUp / PageDown — прокрутка\n" +
            "Left / Right — переход к предыдущему / следующему медиа",
            "Справка",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void JumpMessage(int delta)
    {
        var current = MessagesListBox.SelectedIndex;
        var target = Math.Clamp(current + delta, 0, MessagesListBox.Items.Count - 1);
        MessagesListBox.SelectedIndex = target;
        MessagesListBox.ScrollIntoView(MessagesListBox.SelectedItem);
    }

    private void JumpToMedia(int direction)
    {
        if (navigationService is null || currentChat is null)
            return;

        var targetIndex = navigationService.FindNextMessageWithMedia(
            MessagesListBox.SelectedIndex,
            direction);
        if (targetIndex < 0 || targetIndex >= currentChat.Messages.Count)
            return;

        MessagesListBox.SelectedIndex = targetIndex;
        MessagesListBox.ScrollIntoView(MessagesListBox.SelectedItem);
    }

    private void SaveSessionState()
    {
        var state = new SessionState
        {
            LastFolder = currentChat?.Info.RootFolder,
            LastMessageIndex = MessagesListBox.SelectedIndex,
            LastSearchText = SearchTextBox.Text
        };
        SessionStateService.SaveState(state);
    }
}