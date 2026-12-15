namespace Chat.Core;

public enum PacketType
{
    Login,
    LoginResponse,
    ChatMessage,
    SystemMessage,
    UserListUpdate,
    EditMessage,
    DeleteMessage,
    ChatHistory
}
