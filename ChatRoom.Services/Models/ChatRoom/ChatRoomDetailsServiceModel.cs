using System.Collections.Generic;

using ChatRoom.Services.Models.Message;

namespace ChatRoom.Services.Models.ChatRoom
{
    public class ChatRoomDetailsServiceModel
    {
        public int Id { get; init; }

        public string Name { get; init; }

        public string CurrentUser { get; init; }

        public string OwnerId { get; init; }

        public IEnumerable<MessageServiceModel> Messages { get; init; } = new List<MessageServiceModel>();

        public IEnumerable<string> Members { get; init; } = new List<string>();
    }
}
