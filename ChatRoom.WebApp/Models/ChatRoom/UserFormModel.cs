using System.Collections.Generic;

using ChatRoom.Services.Models.User;

namespace ChatRoom.WebApp.Models.ChatRoom
{
    public class UserFormModel
    {
        /// <summary>The chat room id (posted back by the user-selection form).</summary>
        public int Id { get; set; }

        public string RoomName { get; set; }

        public ICollection<UserServiceModel> Users { get; set; } = new List<UserServiceModel>();
    }
}
