using System.Collections.ObjectModel;
using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Graphics;
using DotAndGame.Services;
using DotAndGame.Shared;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly GameFieldDrawable _gameField = new();
    private readonly ObservableCollection<Player> _players = new();
    private TcpGameClient? _client;

    public MainPage()
    {
        InitializeComponent();
        GameGraphicsView.Drawable = _gameField;
        BindableLayout.SetItemsSource(PlayersList, _players);
        if (DeviceInfo.Platform == DevicePlatform.Android && DeviceInfo.DeviceType == DeviceType.Virtual)
            HostEntry.Text = "10.0.2.2";
    }

    private async void Connect_Clicked(object sender, EventArgs e)
    {
        if (_client is not null)
            return;

        string name = UserNameEntry.Text?.Trim() ?? "";
        string host = HostEntry.Text?.Trim() ?? "";
        if (name.Length == 0 || host.Length == 0)
        {
            ShowStatus("Введите имя и адрес сервера.");
            return;
        }

        var client = new TcpGameClient();
        _client = client;
        ConnectButton.IsEnabled = false;
        ConnectButton.Text = "Подключение…";
        StatusLabel.IsVisible = false;

        try
        {
            var initial = await client.ConnectAsync(host, 8888, name);
            if (_client != client)
                return;

            ApplyMessage(initial);
            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;

            // Продолжения await выполняются в UI-потоке страницы.
            client.MessageReceived += ApplyMessage;
            await client.ReceiveAsync();
        }
        catch (Exception ex) when (ex is IOException or SocketException or InvalidOperationException
                                   or OperationCanceledException or JsonException or ArgumentException)
        {
            if (_client == client)
            {
                string reason = GameLayout.IsVisible ? "Соединение с сервером потеряно." :
                    ex is OperationCanceledException ? "Сервер не ответил за 10 секунд." :
                    $"Не удалось войти. {ex.Message}";
                Disconnect();
                ShowStatus(reason);
            }
        }
    }

    private void ApplyMessage(GameMessage message)
    {
        if (message.Type is "GameState" or "Players" && message.Players is not null)
        {
            _players.Clear();
            foreach (var player in message.Players)
                _players.Add(player);
        }

        switch (message.Type)
        {
            case "GameState" when message.Points is not null:
                _gameField.Points.Clear();
                _gameField.Points.AddRange(message.Points);
                GameGraphicsView.Invalidate();
                break;

            case "PointAdded" when message is { X: float x, Y: float y, PlayerId: string id, Color: string color }:
                _gameField.Points.Add(new GamePoint(x, y, id, color));
                GameGraphicsView.Invalidate();
                break;
        }
    }

    private async void GameGraphicsView_StartInteraction(object sender, TouchEventArgs e)
    {
        var client = _client;
        if (client is null || e.Touches.Length == 0 ||
            GameGraphicsView.Width <= 0 || GameGraphicsView.Height <= 0)
            return;

        var touch = e.Touches[0];
        float x = (float)(touch.X / GameGraphicsView.Width);
        float y = (float)(touch.Y / GameGraphicsView.Height);
        if (x is not (>= 0 and <= 1) || y is not (>= 0 and <= 1))
            return;

        try
        {
            await client.SendPointAsync(x, y);
        }
        catch (Exception ex) when (ex is IOException or SocketException or InvalidOperationException)
        {
            if (_client == client)
            {
                Disconnect();
                ShowStatus("Не удалось отправить точку. Подключитесь снова.");
            }
        }
    }

    private void ShowStatus(string text)
    {
        StatusLabel.Text = text;
        StatusLabel.IsVisible = true;
    }

    private void Leave_Clicked(object sender, EventArgs e) => Disconnect();

    protected override void OnDisappearing()
    {
        Disconnect();
        base.OnDisappearing();
    }

    private void Disconnect()
    {
        var client = _client;
        _client = null;
        if (client is not null)
        {
            client.MessageReceived -= ApplyMessage;
            client.Dispose();
        }

        _players.Clear();
        _gameField.Points.Clear();
        GameLayout.IsVisible = false;
        LoginLayout.IsVisible = true;
        ConnectButton.Text = "Подключиться";
        ConnectButton.IsEnabled = true;
    }
}
