using System.Collections.Generic;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Models.Home
{
    public class HomeServiceModel
    {
        public List<ChatRoomServiceModel> ChatRooms { get; init; } = new List<ChatRoomServiceModel>();
    }
}
