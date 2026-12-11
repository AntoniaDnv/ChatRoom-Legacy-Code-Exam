using System.Threading.Tasks;

using ChatRoom.Services.Models.Home;

namespace ChatRoom.Services.Contracts
{
    public interface IHomeService
    {
        /// <summary>All rooms the user is a member of.</summary>
        Task<HomeServiceModel> GetUserRoomsAsync(string userId);
    }
}
