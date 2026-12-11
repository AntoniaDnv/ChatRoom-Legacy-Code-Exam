using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Home;
using ChatRoom.WebApp.Claims;
using ChatRoom.WebApp.Models.ChatRoom;
using ChatRoom.WebApp.Models.Home;

using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly IHomeService homeService;

        public HomeController(IHomeService homeService)
        {
            this.homeService = homeService;
        }

        public async Task<IActionResult> Index()
        {
            if (this.User.Identity?.IsAuthenticated != true)
            {
                return this.View();
            }

            HomeServiceModel rooms = await this.homeService.GetUserRoomsAsync(this.User.Id());

            HomeViewModel model = new HomeViewModel
            {
                ChatRooms = rooms.ChatRooms
                    .Select(r => new ChatRoomModel { Id = r.Id, Name = r.Name, Owner = r.Owner })
                    .ToList(),
            };

            return this.View(model);
        }

        public IActionResult Error401()
            => this.View();

        public IActionResult Error404()
            => this.View();
    }
}
