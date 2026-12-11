using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Data
{
    public class ApplicationDbContext : IdentityDbContext<ChatUser>
    {
        private readonly bool seedDb;

        // Database creation is done once at application startup (Program.cs),
        // not in the constructor, so creating a context performs no I/O.
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, bool seedDb = true)
            : base(options)
        {
            this.seedDb = seedDb;
        }

        public DbSet<ChatRoom> ChatRooms { get; set; } = null!;

        public DbSet<Message> Messages { get; set; } = null!;

        public DbSet<ChatRoomUser> ChatRoomsUsers { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ChatRoomUser>(entity =>
            {
                entity.HasKey(cu => new { cu.ChatRoomId, cu.ChatUserId });

                entity.HasOne<ChatRoom>()
                    .WithMany(r => r.Members)
                    .HasForeignKey(cu => cu.ChatRoomId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(cu => cu.ChatUser)
                    .WithMany(u => u.IsMemberOf)
                    .HasForeignKey(cu => cu.ChatUserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder
                .Entity<ChatRoom>()
                .HasOne(r => r.Owner)
                .WithMany(u => u.IsOwnerOf)
                .HasForeignKey(t => t.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder
                .Entity<Message>()
                .HasOne(t => t.ChatRoom)
                .WithMany(b => b.Messages)
                .HasForeignKey(t => t.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);

            if (this.seedDb)
            {
                ChatRoomSeed.SeedDatabase(builder);
            }
        }
    }
}
