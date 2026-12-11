using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Home;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class HomeService : IHomeService
    {
        private readonly ApplicationDbContext dbContext;

        public HomeService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<HomeServiceModel> GetUserRoomsAsync(string userId)
        {
            var rooms = await this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(r => r.Members.Any(m => m.ChatUserId == userId))
                .OrderBy(r => r.Id)
                .Select(r => new ChatRoomServiceModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    Owner = r.Owner.UserName,
                    OwnerId = r.OwnerId,
                })
                .ToListAsync();

            return new HomeServiceModel { ChatRooms = rooms };
        }
    }
}
