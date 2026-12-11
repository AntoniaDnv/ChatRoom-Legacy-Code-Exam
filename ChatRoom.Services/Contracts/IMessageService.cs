using System.Threading.Tasks;

using ChatRoom.Services.Models;

namespace ChatRoom.Services.Contracts
{
    public interface IMessageService
    {
        /// <summary>Posts a message. Fails with RoomNotFound or NotMember.</summary>
        Task<OperationResult> SaveMessageAsync(int chatRoomId, string userId, string content);
    }
}
