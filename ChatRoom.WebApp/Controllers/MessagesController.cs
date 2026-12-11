using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models;
using ChatRoom.WebApp.Claims;
using ChatRoom.WebApp.Models.Message;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class MessagesController : Controller
    {
        private readonly IMessageService messageService;

        public MessagesController(IMessageService messageService)
        {
            this.messageService = messageService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(int chatRoomId, MessageFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                ModelError error = this.ModelState.Values.SelectMany(entry => entry.Errors).LastOrDefault();
                this.TempData["Error"] = error?.ErrorMessage;

                return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
            }

            OperationResult result = await this.messageService.SaveMessageAsync(chatRoomId, this.User.Id(), model.NewMessage);
            switch (result)
            {
                case OperationResult.RoomNotFound:
                    return this.NotFound();
                case OperationResult.NotMember:
                    return this.Unauthorized();
            }

            return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
        }
    }
}
