using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class HomeServiceTests : UnitTestsBase
    {
        private IHomeService homeService;

        [SetUp]
        public void SetUp()
        {
            this.homeService = new HomeService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsCorrectChatRooms()
        {
            var result = await this.homeService.GetUserRoomsAsync(this.testDb.GuestUser.Id);

            Assert.That(result.ChatRooms, Has.Count.EqualTo(2));
            Assert.Multiple(() =>
            {
                Assert.That(result.ChatRooms.Select(r => r.Id), Is.EqualTo(new[] { 1, 2 }));
                Assert.That(result.ChatRooms[0].Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(result.ChatRooms[0].Owner, Is.EqualTo(this.testDb.GuestUser.UserName));
                Assert.That(result.ChatRooms[1].Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
                Assert.That(result.ChatRooms[1].Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            });
        }

        [Test]
        public async Task Test_GetUserRooms_UserWithoutRooms_ReturnsEmpty()
        {
            var result = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            Assert.That(result.ChatRooms, Is.Empty);
        }

        [Test]
        public async Task Test_GetUserRooms_IncludesNewlyCreatedRoom()
        {
            await new ChatService(this.dbContext).SaveChatRoomAsync("Maria Room", this.testDb.UserMaria.Id);

            var result = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            Assert.That(result.ChatRooms, Has.Count.EqualTo(1));
            Assert.That(result.ChatRooms[0].Owner, Is.EqualTo(this.testDb.UserMaria.UserName));
        }
    }
}
