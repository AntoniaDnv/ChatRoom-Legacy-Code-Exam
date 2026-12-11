using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            var result = await this.messageService.SaveMessageAsync(1, this.testDb.GuestUser.Id, "Hello world");

            Assert.That(result, Is.EqualTo(OperationResult.Success));
            using var assertContext = this.CreateAssertContext();
            var message = assertContext.Messages.Single();
            Assert.Multiple(() =>
            {
                Assert.That(message.Content, Is.EqualTo("Hello world"));
                Assert.That(message.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(message.ChatRoomId, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task Test_SaveComment_NonMember_IsRejected()
        {
            var result = await this.messageService.SaveMessageAsync(1, this.testDb.UserMaria.Id, "Intruder");

            Assert.That(result, Is.EqualTo(OperationResult.NotMember));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.Messages, Is.Empty);
        }

        [Test]
        public async Task Test_SaveComment_MissingRoom_IsRejected()
        {
            var result = await this.messageService.SaveMessageAsync(999, this.testDb.GuestUser.Id, "Nowhere");

            Assert.That(result, Is.EqualTo(OperationResult.RoomNotFound));
            using var assertContext = this.CreateAssertContext();
            Assert.That(assertContext.Messages, Is.Empty);
        }
    }
}
