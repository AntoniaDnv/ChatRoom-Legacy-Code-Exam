using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            this.dbContext.Messages.AddRange(
                new Message { Content = "Hello", ChatRoomId = 1, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Hi", ChatRoomId = 1, OwnerId = this.testDb.GuestUserTwo.Id });
            await this.dbContext.SaveChangesAsync();

            var result = await this.chatService.GetChatDetailsAsync(1, this.testDb.GuestUser.Id);

            Assert.That(result.Status, Is.EqualTo(OperationResult.Success));
            var details = result.Data;
            Assert.Multiple(() =>
            {
                Assert.That(details.Id, Is.EqualTo(1));
                Assert.That(details.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUser.UserName));
                Assert.That(details.Members, Is.EquivalentTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
                Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "Hello", "Hi" }));
                Assert.That(details.Messages.Select(m => m.Owner), Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            });
        }

        [Test]
        public async Task Test_GetChatDetails_MissingRoom_ReturnsRoomNotFound()
        {
            var result = await this.chatService.GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(result.Status, Is.EqualTo(OperationResult.RoomNotFound));
            Assert.That(result.Data, Is.Null);
        }

        [Test]
        public async Task Test_GetChatDetails_NonMember_ReturnsNotMember()
        {
            var result = await this.chatService.GetChatDetailsAsync(1, this.testDb.UserMaria.Id);

            Assert.That(result.Status, Is.EqualTo(OperationResult.NotMember));
            Assert.That(result.Data, Is.Null);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            int id = await this.chatService.SaveChatRoomAsync("New Room", this.testDb.UserMaria.Id);

            using var assertContext = this.CreateAssertContext();
            var room = await assertContext.ChatRooms.Include(r => r.Members).SingleAsync(r => r.Id == id);
            Assert.Multiple(() =>
            {
                Assert.That(id, Is.Not.EqualTo(1).And.Not.EqualTo(2));
                Assert.That(room.Name, Is.EqualTo("New Room"));
                Assert.That(room.OwnerId, Is.EqualTo(this.testDb.UserMaria.Id));
                Assert.That(room.Members.Select(m => m.ChatUserId), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
                Assert.That(assertContext.ChatRooms.Count(), Is.EqualTo(3));
            });
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            this.dbContext.Messages.Add(new Message { Content = "Bye", ChatRoomId = 1, OwnerId = this.testDb.GuestUser.Id });
            await this.dbContext.SaveChangesAsync();

            var result = await this.chatService.DeleteChatRoomAsync(1, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.Success));
            using var assertContext = this.CreateAssertContext();
            Assert.Multiple(() =>
            {
                Assert.That(assertContext.ChatRooms.Any(r => r.Id == 1), Is.False);
                Assert.That(assertContext.ChatRoomsUsers.Any(cu => cu.ChatRoomId == 1), Is.False);
                Assert.That(assertContext.Messages.Any(m => m.ChatRoomId == 1), Is.False);
                Assert.That(assertContext.ChatRoomsUsers.Count(cu => cu.ChatRoomId == 2), Is.EqualTo(2));
                Assert.That(assertContext.Users.Count(), Is.EqualTo(3));
            });
        }

        [Test]
        public async Task Test_DeleteChatRoom_NonOwner_DoesNotDelete()
        {
            var result = await this.chatService.DeleteChatRoomAsync(1, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(OperationResult.NotOwner));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRooms.Any(r => r.Id == 1), Is.True);
        }

        [Test]
        public async Task Test_DeleteChatRoom_MissingRoom_ReturnsRoomNotFound()
        {
            var result = await this.chatService.DeleteChatRoomAsync(999, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.RoomNotFound));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRooms.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            var result = await this.chatService.EditChatRoomAsync(1, "Renamed Room", this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.Success));
            using var assertContext = this.CreateAssertContext();
            var room = await assertContext.ChatRooms.SingleAsync(r => r.Id == 1);
            Assert.Multiple(() =>
            {
                Assert.That(room.Name, Is.EqualTo("Renamed Room"));
                Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(assertContext.ChatRooms.Single(r => r.Id == 2).Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            });
        }

        [Test]
        public async Task Test_EditChatRoom_NonOwner_DoesNotChange()
        {
            var result = await this.chatService.EditChatRoomAsync(1, "Hacked", this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(OperationResult.NotOwner));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRooms.Single(r => r.Id == 1).Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
        }

        [Test]
        public async Task Test_GetOwnedChatRoom_ReturnsCorrectResults()
        {
            var owned = await this.chatService.GetOwnedChatRoomAsync(1, this.testDb.GuestUser.Id);
            var notOwned = await this.chatService.GetOwnedChatRoomAsync(1, this.testDb.GuestUserTwo.Id);
            var missing = await this.chatService.GetOwnedChatRoomAsync(999, this.testDb.GuestUser.Id);

            Assert.Multiple(() =>
            {
                Assert.That(owned.Status, Is.EqualTo(OperationResult.Success));
                Assert.That(owned.Data.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(owned.Data.Owner, Is.EqualTo(this.testDb.GuestUser.UserName));
                Assert.That(notOwned.Status, Is.EqualTo(OperationResult.NotOwner));
                Assert.That(missing.Status, Is.EqualTo(OperationResult.RoomNotFound));
            });
        }
    }
}
