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
using Chat.Core;

namespace Chat.Client
{
    public partial class MainWindow : Window
    {
        private readonly IChatClient _chatClient;
        private readonly List<IClientPacketHandler> _handlers;
        private readonly ObservableCollection<DisplayMessage> _messages = new();
        private readonly ObservableCollection<string> _onlineUsers = new();
        private readonly IPacketSerializer _serializer = new JsonPacketSerializer();
        private string? _editingMessageId;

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
                var packet = _serializer.Deserialize(rawData);
                if (packet == null) return;

                switch (packet.Type)
                {
                    case PacketType.LoginResponse:
                        if (packet.IsSuccess)
                        {
                            AddMessageToChat("Система", packet.Content);
                            return;
                        }
                        HandleServerError(packet.Content);
                        return;

                    case PacketType.ChatHistory:
                        foreach (var oldMsg in packet.History)
                        {
                            var item = new DisplayMessage
                            {
                                Id = oldMsg.MessageId,
                                Sender = oldMsg.Sender,
                                Time = oldMsg.Timestamp.ToString("HH:mm:ss"),
                                Text = oldMsg.Content,
                                CanModify = false
                            };
                            _messages.Add(item);
                        }
                        if (_messages.Count > 0)
                            ChatHistoryListBox.ScrollIntoView(_messages.Last());
                        return;

                    case PacketType.ChatMessage:
                        bool isMine = string.Equals(packet.Sender, UsernameTextBox.Text.Trim(), StringComparison.OrdinalIgnoreCase);
                        var newMsg = new DisplayMessage
                        {
                            Id = packet.MessageId,
                            Sender = packet.Sender,
                            Time = packet.Timestamp.ToString("HH:mm:ss"),
                            Text = packet.Content,
                            CanModify = isMine
                        };
                        _messages.Add(newMsg);
                        ChatHistoryListBox.ScrollIntoView(newMsg);
                        return;

                    case PacketType.EditMessage:
                        var toEdit = _messages.FirstOrDefault(m => m.Id == packet.MessageId);
                        if (toEdit != null)
                        {
                            toEdit.Text = packet.Content;
                        }
                        return;

                    case PacketType.DeleteMessage:
                        var toDelete = _messages.FirstOrDefault(m => m.Id == packet.MessageId);
                        if (toDelete != null)
                        {
                            _messages.Remove(toDelete);
                        }
                        return;

                    case PacketType.SystemMessage:
                        AddMessageToChat("Система", packet.Content);
                        return;

                    case PacketType.UserListUpdate:
                        UpdateOnlineUsers(packet.Users);
                        return;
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

            if (_editingMessageId != null)
            {
                string id = _editingMessageId;
                _editingMessageId = null;
                SendButton.Content = "Отправить";
                await _chatClient.EditMessageAsync(id, text);
            }
            else
            {
                await _chatClient.SendMessageAsync(text);
            }
        }

        private void EditMessageMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var selected = (sender as FrameworkElement)?.DataContext as DisplayMessage
                           ?? ChatHistoryListBox.SelectedItem as DisplayMessage;

            if (selected == null) return;

            if (!selected.CanModify)
            {
                MessageBox.Show("Вы можете редактировать только свои сообщения из текущей сессии.", "Недоступно", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _editingMessageId = selected.Id;
            MessageTextBox.Text = selected.Text.Replace(" (ред.)", "");
            MessageTextBox.Focus();
            MessageTextBox.CaretIndex = MessageTextBox.Text.Length;
            SendButton.Content = "Сохранить";
        }

        private async void DeleteMessageMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var selected = (sender as FrameworkElement)?.DataContext as DisplayMessage
                           ?? ChatHistoryListBox.SelectedItem as DisplayMessage;

            if (selected == null) return;

            if (!selected.CanModify)
            {
                MessageBox.Show("Вы можете удалять только свои сообщения из текущей сессии.", "Недоступно", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            await _chatClient.DeleteMessageAsync(selected.Id);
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
