using System.Threading.Tasks;

using ChatRoom.Services.Models;
using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    /// <summary>
    /// Room membership management. Every operation takes the acting user's id;
    /// only the room owner may use it.
    /// </summary>
    public interface IUserService
    {
        /// <summary>Users that are not members of the room.</summary>
        Task<ServiceResult<ChatRoomUsersServiceModel>> GetUsersToAddAsync(int chatRoomId, string currentUserId);

        /// <summary>Members of the room, excluding the owner.</summary>
        Task<ServiceResult<ChatRoomUsersServiceModel>> GetUsersToRemoveAsync(int chatRoomId, string currentUserId);

        Task<OperationResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId);

        Task<OperationResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId);
    }
}
