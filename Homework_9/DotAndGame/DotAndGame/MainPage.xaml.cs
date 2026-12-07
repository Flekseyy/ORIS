using System.Collections.ObjectModel;
using DotAndGame.Services;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpChatClient _client = new();

    private ObservableCollection<string> Messages { get; }
        = [];

    public MainPage()
    {
        InitializeComponent();

        MessagesCollectionView.ItemsSource = Messages;

        _client.MessageReceived += OnMessageReceived;
    }

    private async void ConnectButton_Clicked(
        object sender,
        EventArgs e)
    {
        var userName =
            UserNameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlertAsync(
                "Ошибка",
                "Введите имя пользователя",
                "ОК");

            return;
        }

        try
        {
            await _client.ConnectAsync(
                "127.0.0.1",
                8888,
                userName);

            UserNameLabel.Text =
                $"Пользователь: {userName}";

            LoginLayout.IsVisible = false;
            ChatLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Ошибка подключения",
                ex.Message,
                "ОК");
        }
    }

    private async void SendButton_Clicked(
        object sender,
        EventArgs e)
    {
        var message =
            MessageEntry.Text?.Trim() ?? string.Empty;
        var userName =
            UserNameEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        try
        {
            await _client.SendMessageAsync(message);
            OnMessageReceived(message);
            MessageEntry.Text = string.Empty;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Ошибка отправки",
                ex.Message,
                "ОК");
        }
    }

    private void OnMessageReceived(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Messages.Add(message);
        });
    }
}