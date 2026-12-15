using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Chat.Client.Handlers;
using Chat.Client.Models;
using Chat.Client.Network;

namespace Chat.Client
{
    public partial class MainWindow : Window
    {
        private readonly IChatClient _chatClient;
        private readonly List<IClientPacketHandler> _handlers;
        private readonly ObservableCollection<DisplayMessage> _messages = new();
        private readonly ObservableCollection<string> _onlineUsers = new();

        public MainWindow()
        {
            InitializeComponent();

            ChatHistoryListBox.ItemsSource = _messages;
            UsersListBox.ItemsSource = _onlineUsers;

            _handlers = new List<IClientPacketHandler>
            {
                new ChatMessageHandler(AddMessageToChat),
                new SystemMessageHandler(AddMessageToChat),
                new UserListHandler(UpdateOnlineUsers),
                new ErrorMessageHandler(HandleServerError)
            };

            _chatClient = new TcpChatClient();
            _chatClient.RawMessageReceived += OnRawMessageReceived;
            _chatClient.Disconnected += OnServerDisconnected;
        }

        private async void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            if (_chatClient.IsConnected)
            {
                await _chatClient.DisconnectAsync();
                ResetUiToDisconnectedState();
                return;
            }

            string ip = IpTextBox.Text.Trim();
            string username = UsernameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show("Введите имя пользователя!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(PortTextBox.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Укажите корректный порт (1–65535).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                ConnectButton.IsEnabled = false;
                await _chatClient.ConnectAsync(ip, port, username);
                SetUiToConnectedState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Error);
                ResetUiToDisconnectedState();
            }
        }

        private void OnRawMessageReceived(string rawData)
        {
            Dispatcher.Invoke(() =>
            {
                var parts = rawData.Split(':', 2);
                string type = parts.Length > 1 ? parts[0] : "Message";
                string payload = parts.Length > 1 ? parts[1] : rawData;

                var handler = _handlers.FirstOrDefault(h => h.CanHandle(type));
                if (handler != null)
                {
                    handler.Handle(payload);
                }
                else
                {
                    AddMessageToChat("Сервер", rawData);
                }
            });
        }

        private async void HandleServerError(string errorMessage)
        {
            MessageBox.Show(errorMessage, "Ошибка от сервера", MessageBoxButton.OK, MessageBoxImage.Error);
            await _chatClient.DisconnectAsync();
            ResetUiToDisconnectedState();
        }

        private void UpdateOnlineUsers(IEnumerable<string> users)
        {
            _onlineUsers.Clear();
            foreach (var user in users)
            {
                _onlineUsers.Add(user);
            }
        }

        private void OnServerDisconnected(string reason)
        {
            Dispatcher.Invoke(() =>
            {
                MessageBox.Show(reason, "Соединение потеряно", MessageBoxButton.OK, MessageBoxImage.Warning);
                ResetUiToDisconnectedState();
            });
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            await SendCurrentMessageAsync();
        }

        private async void MessageTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await SendCurrentMessageAsync();
            }
        }

        private async Task SendCurrentMessageAsync()
        {
            string text = MessageTextBox.Text.Trim();
            if (string.IsNullOrEmpty(text) || !_chatClient.IsConnected) return;

            MessageTextBox.Clear();
            await _chatClient.SendMessageAsync(text);
        }

        public void AddMessageToChat(string sender, string text)
        {
            var msg = new DisplayMessage
            {
                Sender = sender,
                Time = DateTime.Now.ToString("HH:mm:ss"),
                Text = text
            };
            _messages.Add(msg);
            ChatHistoryListBox.ScrollIntoView(msg);
        }

        private void SetUiToConnectedState()
        {
            IpTextBox.IsEnabled = false;
            PortTextBox.IsEnabled = false;
            UsernameTextBox.IsEnabled = false;

            ConnectButton.IsEnabled = true;
            ConnectButton.Content = "Отключиться";
            ConnectButton.Background = new SolidColorBrush(Color.FromRgb(244, 67, 54));

            MessageTextBox.IsEnabled = true;
            SendButton.IsEnabled = true;
            MessageTextBox.Focus();
        }

        private void ResetUiToDisconnectedState()
        {
            IpTextBox.IsEnabled = true;
            PortTextBox.IsEnabled = true;
            UsernameTextBox.IsEnabled = true;

            ConnectButton.IsEnabled = true;
            ConnectButton.Content = "Подключиться";
            ConnectButton.Background = new SolidColorBrush(Color.FromRgb(76, 175, 80));

            MessageTextBox.IsEnabled = false;
            SendButton.IsEnabled = false;
            _onlineUsers.Clear();
        }

        protected override void OnClosed(EventArgs e)
        {
            _chatClient.Dispose();
            base.OnClosed(e);
        }
    }
}
