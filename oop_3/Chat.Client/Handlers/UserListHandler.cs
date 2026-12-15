using System;
using System.Collections.Generic;
using System.Linq;

namespace Chat.Client.Handlers
{
    public class UserListHandler : IClientPacketHandler
    {
        private readonly Action<IEnumerable<string>> _onUsersUpdated;

        public UserListHandler(Action<IEnumerable<string>> onUsersUpdated)
        {
            _onUsersUpdated = onUsersUpdated;
        }

        public bool CanHandle(string packetType) => packetType == "UserList";

        public void Handle(string payload)
        {
            var users = payload.Split(',', StringSplitOptions.RemoveEmptyEntries)
                               .Select(u => u.Trim());

            _onUsersUpdated?.Invoke(users);
        }
    }
}