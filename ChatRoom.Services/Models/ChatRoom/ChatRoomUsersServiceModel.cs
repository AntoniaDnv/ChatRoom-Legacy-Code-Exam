using System.Collections.Generic;

using ChatRoom.Services.Models.User;

namespace ChatRoom.Services.Models.ChatRoom
{
    /// <summary>A room together with users that can be added to / removed from it.</summary>
    public class ChatRoomUsersServiceModel
    {
        public int Id { get; init; }

        public string RoomName { get; init; }

        public ICollection<UserServiceModel> Users { get; init; } = new List<UserServiceModel>();
    }
}
