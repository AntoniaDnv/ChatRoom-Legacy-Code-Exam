using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.User;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<ServiceResult<ChatRoomUsersServiceModel>> GetUsersToAddAsync(int chatRoomId, string currentUserId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == chatRoomId);
            OperationResult access = CheckOwner(room, currentUserId);
            if (access != OperationResult.Success)
            {
                return ServiceResult<ChatRoomUsersServiceModel>.Failure(access);
            }

            var users = await this.dbContext.Users
                .AsNoTracking()
                .Where(u => !this.dbContext.ChatRoomsUsers
                    .Any(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == u.Id))
                .OrderBy(u => u.UserName)
                .Select(u => new UserServiceModel { Id = u.Id, UserName = u.UserName })
                .ToListAsync();

            return ServiceResult<ChatRoomUsersServiceModel>.Success(
                new ChatRoomUsersServiceModel { Id = room.Id, RoomName = room.Name, Users = users });
        }

        public async Task<ServiceResult<ChatRoomUsersServiceModel>> GetUsersToRemoveAsync(int chatRoomId, string currentUserId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == chatRoomId);
            OperationResult access = CheckOwner(room, currentUserId);
            if (access != OperationResult.Success)
            {
                return ServiceResult<ChatRoomUsersServiceModel>.Failure(access);
            }

            // The owner is never offered for removal: it would lock them out of their own room.
            var users = await this.dbContext.ChatRoomsUsers
                .AsNoTracking()
                .Where(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId != room.OwnerId)
                .OrderBy(cu => cu.ChatUser.UserName)
                .Select(cu => new UserServiceModel { Id = cu.ChatUserId, UserName = cu.ChatUser.UserName })
                .ToListAsync();

            return ServiceResult<ChatRoomUsersServiceModel>.Success(
                new ChatRoomUsersServiceModel { Id = room.Id, RoomName = room.Name, Users = users });
        }

        public async Task<OperationResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            OperationResult access = CheckOwner(room, currentUserId);
            if (access != OperationResult.Success)
            {
                return access;
            }

            if (!await this.UserExistsAsync(userId))
            {
                return OperationResult.UserNotFound;
            }

            if (await this.IsMemberAsync(chatRoomId, userId))
            {
                return OperationResult.AlreadyMember;
            }

            ChatRoomUser membership = new ChatRoomUser { ChatRoomId = chatRoomId, ChatUserId = userId };
            this.dbContext.ChatRoomsUsers.Add(membership);

            try
            {
                await this.dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // The composite key rejected a duplicate added by a concurrent request.
                this.dbContext.Entry(membership).State = EntityState.Detached;
                if (await this.IsMemberAsync(chatRoomId, userId))
                {
                    return OperationResult.AlreadyMember;
                }

                throw;
            }

            return OperationResult.Success;
        }

        public async Task<OperationResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            OperationResult access = CheckOwner(room, currentUserId);
            if (access != OperationResult.Success)
            {
                return access;
            }

            if (!await this.UserExistsAsync(userId))
            {
                return OperationResult.UserNotFound;
            }

            if (userId == room.OwnerId)
            {
                return OperationResult.CannotRemoveOwner;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers
                .FirstOrDefaultAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
            if (membership == null)
            {
                return OperationResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);

            try
            {
                await this.dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Already removed by a concurrent request.
                return OperationResult.NotMember;
            }

            return OperationResult.Success;
        }

        private static OperationResult CheckOwner(Data.ChatRoom room, string currentUserId)
        {
            if (room == null)
            {
                return OperationResult.RoomNotFound;
            }

            return room.OwnerId == currentUserId ? OperationResult.Success : OperationResult.NotOwner;
        }

        private async Task<bool> UserExistsAsync(string userId)
            => !string.IsNullOrEmpty(userId) && await this.dbContext.Users.AnyAsync(u => u.Id == userId);

        private Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => this.dbContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
    }
}
