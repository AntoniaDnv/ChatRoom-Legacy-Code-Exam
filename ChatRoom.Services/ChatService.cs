using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<ServiceResult<ChatRoomDetailsServiceModel>> GetChatDetailsAsync(int chatRoomId, string userId)
        {
            if (!await this.dbContext.ChatRooms.AnyAsync(r => r.Id == chatRoomId))
            {
                return ServiceResult<ChatRoomDetailsServiceModel>.Failure(OperationResult.RoomNotFound);
            }

            bool isMember = await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
            if (!isMember)
            {
                return ServiceResult<ChatRoomDetailsServiceModel>.Failure(OperationResult.NotMember);
            }

            string currentUserName = await this.dbContext.Users
                .Where(u => u.Id == userId)
                .Select(u => u.UserName)
                .FirstOrDefaultAsync();

            ChatRoomDetailsServiceModel details = await this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(r => r.Id == chatRoomId)
                .Select(r => new ChatRoomDetailsServiceModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    CurrentUser = currentUserName,
                    OwnerId = r.OwnerId,
                    Messages = r.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageServiceModel
                        {
                            Id = m.Id,
                            Content = m.Content,
                            Owner = m.Owner.UserName,
                        })
                        .ToList(),
                    Members = r.Members
                        .Select(m => m.ChatUser.UserName)
                        .ToList(),
                })
                .FirstAsync();

            return ServiceResult<ChatRoomDetailsServiceModel>.Success(details);
        }

        public async Task<ServiceResult<ChatRoomServiceModel>> GetOwnedChatRoomAsync(int chatRoomId, string userId)
        {
            ChatRoomServiceModel room = await this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(r => r.Id == chatRoomId)
                .Select(r => new ChatRoomServiceModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    OwnerId = r.OwnerId,
                    Owner = r.Owner.UserName,
                })
                .FirstOrDefaultAsync();

            if (room == null)
            {
                return ServiceResult<ChatRoomServiceModel>.Failure(OperationResult.RoomNotFound);
            }

            if (room.OwnerId != userId)
            {
                return ServiceResult<ChatRoomServiceModel>.Failure(OperationResult.NotOwner);
            }

            return ServiceResult<ChatRoomServiceModel>.Success(room);
        }

        public async Task<int> SaveChatRoomAsync(string name, string ownerId)
        {
            Data.ChatRoom room = new Data.ChatRoom
            {
                Name = name,
                OwnerId = ownerId,
            };

            // Room and owner membership are saved in one unit of work.
            room.Members.Add(new ChatRoomUser { ChatUserId = ownerId });

            this.dbContext.ChatRooms.Add(room);
            await this.dbContext.SaveChangesAsync();

            return room.Id;
        }

        public async Task<OperationResult> EditChatRoomAsync(int chatRoomId, string name, string userId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return OperationResult.RoomNotFound;
            }

            if (room.OwnerId != userId)
            {
                return OperationResult.NotOwner;
            }

            room.Name = name;
            await this.dbContext.SaveChangesAsync();

            return OperationResult.Success;
        }

        public async Task<OperationResult> DeleteChatRoomAsync(int chatRoomId, string userId)
        {
            // Dependents are loaded so they are removed with the room on every
            // provider (the InMemory test provider only cascades tracked entities).
            Data.ChatRoom room = await this.dbContext.ChatRooms
                .Include(r => r.Members)
                .Include(r => r.Messages)
                .FirstOrDefaultAsync(r => r.Id == chatRoomId);

            if (room == null)
            {
                return OperationResult.RoomNotFound;
            }

            if (room.OwnerId != userId)
            {
                return OperationResult.NotOwner;
            }

            this.dbContext.ChatRooms.Remove(room);
            await this.dbContext.SaveChangesAsync();

            return OperationResult.Success;
        }
    }
}
