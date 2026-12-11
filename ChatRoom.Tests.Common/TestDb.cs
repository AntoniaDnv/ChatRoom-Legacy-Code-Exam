using System;

using ChatRoom.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Tests.Common
{
    /// <summary>
    /// An isolated, seeded InMemory database. Every instance uses its own store.
    /// </summary>
    public class TestDb
    {
        private readonly string uniqueDbName;

        public TestDb()
        {
            this.uniqueDbName = $"ChatRoom-TestDb-{Guid.NewGuid()}";
            this.SeedDatabase();
        }

        public ChatUser GuestUser { get; private set; } = null!;

        public ChatUser GuestUserTwo { get; private set; } = null!;

        public ChatUser UserMaria { get; private set; } = null!;

        public Data.ChatRoom LondonChatRoom { get; private set; } = null!;

        public Data.ChatRoom UniChatRoom { get; private set; } = null!;

        public ApplicationDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

            optionsBuilder.UseInMemoryDatabase(this.uniqueDbName);

            return new ApplicationDbContext(optionsBuilder.Options, false);
        }

        private static ChatUser CreateUser(string userName, string email)
        {
            // Users are created synchronously (no blocking on async Identity APIs);
            // the password equals the user name, as in the application seed.
            var user = new ChatUser
            {
                UserName = userName,
                NormalizedUserName = userName.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                SecurityStamp = Guid.NewGuid().ToString(),
            };
            user.PasswordHash = new PasswordHasher<ChatUser>().HashPassword(user, userName);

            return user;
        }

        private void SeedDatabase()
        {
            using ApplicationDbContext dbContext = this.CreateDbContext();
            string suffix = Guid.NewGuid().ToString("N")[..8];

            this.GuestUser = CreateUser($"guest{suffix}", "guest@mail.com");
            this.GuestUserTwo = CreateUser($"guestTwo{suffix}", "guestTwo@mail.com");
            this.UserMaria = CreateUser($"Maria{suffix}", "maria@mail.com");
            dbContext.Users.AddRange(this.GuestUser, this.GuestUserTwo, this.UserMaria);

            // GuestUser has LondonChatRoom
            this.LondonChatRoom = new Data.ChatRoom
            {
                Id = 1,
                Name = "Our Journey to London",
                OwnerId = this.GuestUser.Id,
            };
            dbContext.Add(this.LondonChatRoom);

            // GuestUserTwo has UniChatRoom
            this.UniChatRoom = new Data.ChatRoom
            {
                Id = 2,
                Name = "Informatics University Group",
                OwnerId = this.GuestUserTwo.Id,
            };
            dbContext.Add(this.UniChatRoom);

            dbContext.AddRange(
                new ChatRoomUser { ChatRoomId = this.LondonChatRoom.Id, ChatUserId = this.GuestUser.Id },
                new ChatRoomUser { ChatRoomId = this.LondonChatRoom.Id, ChatUserId = this.GuestUserTwo.Id },
                new ChatRoomUser { ChatRoomId = this.UniChatRoom.Id, ChatUserId = this.GuestUser.Id },
                new ChatRoomUser { ChatRoomId = this.UniChatRoom.Id, ChatUserId = this.GuestUserTwo.Id });

            dbContext.SaveChanges();
        }
    }
}
