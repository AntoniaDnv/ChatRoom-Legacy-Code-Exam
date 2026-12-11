using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.WebApp.Claims;
using ChatRoom.WebApp.Models.ChatRoom;
using ChatRoom.WebApp.Models.Message;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class ChatRoomController : Controller
    {
        private readonly IChatService chatService;
        private readonly IUserService userService;

        public ChatRoomController(IChatService chatService, IUserService userService)
        {
            this.chatService = chatService;
            this.userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            ServiceResult<ChatRoomDetailsServiceModel> result =
                await this.chatService.GetChatDetailsAsync(id, this.User.Id());
            if (!result.Succeeded)
            {
                return this.ToErrorResult(result.Status);
            }

            ChatRoomDetailsServiceModel details = result.Data;
            ChatRoomViewModel model = new ChatRoomViewModel
            {
                Id = details.Id,
                CurrentUser = details.CurrentUser,
                OwnerId = details.OwnerId,
                Messages = details.Messages
                    .Select(m => new MessageViewModel { Content = m.Content, Owner = m.Owner })
                    .ToList(),
                Members = details.Members,
            };

            return this.View(model);
        }

        [HttpGet]
        public IActionResult Create()
            => this.View(new ChatRoomFormModel());

        [HttpPost]
        public async Task<IActionResult> Create(ChatRoomFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            await this.chatService.SaveChatRoomAsync(model.Name, this.User.Id());

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            ServiceResult<ChatRoomServiceModel> result =
                await this.chatService.GetOwnedChatRoomAsync(id, this.User.Id());
            if (!result.Succeeded)
            {
                return this.ToErrorResult(result.Status);
            }

            ChatRoomModel model = new ChatRoomModel
            {
                Id = result.Data.Id,
                Name = result.Data.Name,
                Owner = result.Data.OwnerId,
            };

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(ChatRoomModel model)
        {
            OperationResult result = await this.chatService.DeleteChatRoomAsync(model.Id, this.User.Id());
            if (result != OperationResult.Success)
            {
                return this.ToErrorResult(result);
            }

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ServiceResult<ChatRoomServiceModel> result =
                await this.chatService.GetOwnedChatRoomAsync(id, this.User.Id());
            if (!result.Succeeded)
            {
                return this.ToErrorResult(result.Status);
            }

            return this.View(new ChatRoomFormModel { Name = result.Data.Name });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, ChatRoomFormModel model)
        {
            // Same order as before the refactoring: existence, ownership, then validation.
            ServiceResult<ChatRoomServiceModel> access =
                await this.chatService.GetOwnedChatRoomAsync(id, this.User.Id());
            if (!access.Succeeded)
            {
                return this.ToErrorResult(access.Status);
            }

            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            OperationResult result = await this.chatService.EditChatRoomAsync(id, model.Name, this.User.Id());
            if (result != OperationResult.Success)
            {
                return this.ToErrorResult(result);
            }

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> AddUser(int chatRoomId)
        {
            ServiceResult<ChatRoomUsersServiceModel> result =
                await this.userService.GetUsersToAddAsync(chatRoomId, this.User.Id());

            return result.Succeeded
                ? this.View(ToUserFormModel(result.Data))
                : this.ToErrorResult(result.Status);
        }

        // The user-selection form posts the room id as "Id" and the selected user as "userId".
        [HttpPost]
        public async Task<IActionResult> AddUser(string userId, UserFormModel model)
        {
            OperationResult result = await this.userService.AddUserToRoomAsync(model.Id, userId, this.User.Id());

            return this.MembershipResult(result, model.Id, "The user is already a member of this room.");
        }

        [HttpGet]
        public async Task<IActionResult> RemoveUser(int chatRoomId)
        {
            ServiceResult<ChatRoomUsersServiceModel> result =
                await this.userService.GetUsersToRemoveAsync(chatRoomId, this.User.Id());

            return result.Succeeded
                ? this.View(ToUserFormModel(result.Data))
                : this.ToErrorResult(result.Status);
        }

        [HttpPost]
        public async Task<IActionResult> RemoveUser(string userId, UserFormModel model)
        {
            OperationResult result = await this.userService.RemoveUserFromRoomAsync(model.Id, userId, this.User.Id());

            return this.MembershipResult(result, model.Id, "The user is not a member of this room.");
        }

        private static UserFormModel ToUserFormModel(ChatRoomUsersServiceModel data)
            => new UserFormModel
            {
                Id = data.Id,
                RoomName = data.RoomName,
                Users = data.Users,
            };

        private IActionResult MembershipResult(OperationResult result, int chatRoomId, string conflictMessage)
        {
            switch (result)
            {
                case OperationResult.Success:
                    // Show the up-to-date membership list.
                    return this.RedirectToAction(nameof(this.Details), new { id = chatRoomId });
                case OperationResult.AlreadyMember:
                case OperationResult.NotMember:
                    this.TempData["Error"] = conflictMessage;
                    return this.RedirectToAction(nameof(this.Details), new { id = chatRoomId });
                case OperationResult.CannotRemoveOwner:
                    this.TempData["Error"] = "The room owner cannot be removed.";
                    return this.RedirectToAction(nameof(this.Details), new { id = chatRoomId });
                default:
                    return this.ToErrorResult(result);
            }
        }

        private IActionResult ToErrorResult(OperationResult result)
            => result is OperationResult.NotOwner or OperationResult.NotMember
                ? this.Unauthorized()
                : this.NotFound();
    }
}
