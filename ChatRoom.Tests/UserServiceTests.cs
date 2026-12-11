using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            var result = await this.userService.GetUsersToAddAsync(1, this.testDb.GuestUser.Id);

            Assert.That(result.Status, Is.EqualTo(OperationResult.Success));
            Assert.Multiple(() =>
            {
                Assert.That(result.Data.Id, Is.EqualTo(1));
                Assert.That(result.Data.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(result.Data.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            });
        }

        [Test]
        public async Task Test_GetUsersToAdd_NonOwner_ReturnsNotOwner()
        {
            var result = await this.userService.GetUsersToAddAsync(1, this.testDb.GuestUserTwo.Id);

            Assert.That(result.Status, Is.EqualTo(OperationResult.NotOwner));
            Assert.That(result.Data, Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            var result = await this.userService.AddUserToRoomAsync(1, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.Success));
            using var assertContext = this.CreateAssertContext();
            Assert.Multiple(() =>
            {
                Assert.That(assertContext.ChatRoomsUsers.Count(cu => cu.ChatRoomId == 1 && cu.ChatUserId == this.testDb.UserMaria.Id), Is.EqualTo(1));
                Assert.That(assertContext.ChatRoomsUsers.Count(cu => cu.ChatRoomId == 1), Is.EqualTo(3));
                Assert.That(assertContext.ChatRoomsUsers.Count(cu => cu.ChatRoomId == 2), Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Test_AddUserToRoom_Duplicate_ReturnsAlreadyMember()
        {
            await this.userService.AddUserToRoomAsync(1, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);
            var result = await this.userService.AddUserToRoomAsync(1, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.AlreadyMember));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRoomsUsers.Count(cu => cu.ChatRoomId == 1 && cu.ChatUserId == this.testDb.UserMaria.Id), Is.EqualTo(1));
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwner_ReturnsNotOwner()
        {
            var result = await this.userService.AddUserToRoomAsync(1, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(OperationResult.NotOwner));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRoomsUsers.Count(), Is.EqualTo(4));
        }

        [Test]
        public async Task Test_AddUserToRoom_MissingRoom_ReturnsRoomNotFound()
        {
            var result = await this.userService.AddUserToRoomAsync(999, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.RoomNotFound));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRoomsUsers.Count(), Is.EqualTo(4));
        }

        [Test]
        public async Task Test_AddUserToRoom_MissingUser_ReturnsUserNotFound()
        {
            var result = await this.userService.AddUserToRoomAsync(1, "no-such-user", this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.UserNotFound));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRoomsUsers.Count(), Is.EqualTo(4));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            await this.userService.AddUserToRoomAsync(1, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            var result = await this.userService.GetUsersToRemoveAsync(1, this.testDb.GuestUser.Id);

            Assert.That(result.Status, Is.EqualTo(OperationResult.Success));
            // Members of the room except the owner.
            Assert.That(
                result.Data.Users.Select(u => u.Id),
                Is.EquivalentTo(new[] { this.testDb.GuestUserTwo.Id, this.testDb.UserMaria.Id }));
        }

        [Test]
        public async Task Test_GetUsersToRemove_NonOwner_ReturnsNotOwner()
        {
            var result = await this.userService.GetUsersToRemoveAsync(1, this.testDb.UserMaria.Id);

            Assert.That(result.Status, Is.EqualTo(OperationResult.NotOwner));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            var result = await this.userService.RemoveUserFromRoomAsync(1, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.Success));
            using var assertContext = this.CreateAssertContext();
            Assert.Multiple(() =>
            {
                Assert.That(assertContext.ChatRoomsUsers.Any(cu => cu.ChatRoomId == 1 && cu.ChatUserId == this.testDb.GuestUserTwo.Id), Is.False);
                Assert.That(assertContext.ChatRoomsUsers.Any(cu => cu.ChatRoomId == 2 && cu.ChatUserId == this.testDb.GuestUserTwo.Id), Is.True);
                Assert.That(assertContext.ChatRoomsUsers.Count(), Is.EqualTo(3));
                Assert.That(assertContext.Users.Count(), Is.EqualTo(3));
            });
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwner_ReturnsNotOwner()
        {
            var result = await this.userService.RemoveUserFromRoomAsync(1, this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(OperationResult.NotOwner));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRoomsUsers.Count(), Is.EqualTo(4));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_Owner_ReturnsCannotRemoveOwner()
        {
            var result = await this.userService.RemoveUserFromRoomAsync(1, this.testDb.GuestUser.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.CannotRemoveOwner));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRoomsUsers.Any(cu => cu.ChatRoomId == 1 && cu.ChatUserId == this.testDb.GuestUser.Id), Is.True);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NotMember_ReturnsNotMember()
        {
            var result = await this.userService.RemoveUserFromRoomAsync(1, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(OperationResult.NotMember));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRoomsUsers.Count(), Is.EqualTo(4));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_InvalidRoomOrUser_ReturnsNotFound()
        {
            var missingRoom = await this.userService.RemoveUserFromRoomAsync(999, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);
            var missingUser = await this.userService.RemoveUserFromRoomAsync(1, "no-such-user", this.testDb.GuestUser.Id);

            Assert.Multiple(() =>
            {
                Assert.That(missingRoom, Is.EqualTo(OperationResult.RoomNotFound));
                Assert.That(missingUser, Is.EqualTo(OperationResult.UserNotFound));
            });
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.ChatRoomsUsers.Count(), Is.EqualTo(4));
        }
    }
}
