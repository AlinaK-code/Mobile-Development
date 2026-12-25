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

    public MainWindow()
    {
        InitializeComponent();
        Closing += (_, _) => SaveSessionState();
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

            ParticipantsListBox.ItemsSource = currentChat.Participants;
            MediaListBox.ItemsSource = searchService.MessagesWithMedia();
            MessagesListBox.ItemsSource = currentChat.Messages;

            Title = $"Навигатор по чату WhatsApp — {currentChat.Info.ChatName} " +
                    $"({currentChat.Info.MessageCount} сообщений)";
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Не удалось загрузить чат:\n{exception.Message}",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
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
        MessagesListBox.ItemsSource = searchService.Search(query);
    }

    private void MediaListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MediaListBox.SelectedItem is Message message)
            PreviewHost.Content = new MediaPreviewControl(message);
    }

    private void MessagesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MessagesListBox.SelectedItem is Message message && message.Attachments.Count > 0)
            PreviewHost.Content = new MediaPreviewControl(message);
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