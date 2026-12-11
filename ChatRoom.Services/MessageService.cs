using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext dbContext;

        public MessageService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<OperationResult> SaveMessageAsync(int chatRoomId, string userId, string content)
        {
            if (!await this.dbContext.ChatRooms.AnyAsync(r => r.Id == chatRoomId))
            {
                return OperationResult.RoomNotFound;
            }

            bool isMember = await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
            if (!isMember)
            {
                return OperationResult.NotMember;
            }

            this.dbContext.Messages.Add(new Message
            {
                Content = content,
                ChatRoomId = chatRoomId,
                OwnerId = userId,
            });

            await this.dbContext.SaveChangesAsync();

            return OperationResult.Success;
        }
    }
}
