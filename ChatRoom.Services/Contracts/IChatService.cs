using System.Threading.Tasks;

using ChatRoom.Services.Models;
using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        /// <summary>Room details for a member. Fails with RoomNotFound or NotMember.</summary>
        Task<ServiceResult<ChatRoomDetailsServiceModel>> GetChatDetailsAsync(int chatRoomId, string userId);

        /// <summary>A room the user owns. Fails with RoomNotFound or NotOwner.</summary>
        Task<ServiceResult<ChatRoomServiceModel>> GetOwnedChatRoomAsync(int chatRoomId, string userId);

        /// <summary>Creates a room and makes the owner its first member. Returns the new room id.</summary>
        Task<int> SaveChatRoomAsync(string name, string ownerId);

        Task<OperationResult> EditChatRoomAsync(int chatRoomId, string name, string userId);

        Task<OperationResult> DeleteChatRoomAsync(int chatRoomId, string userId);
    }
}
