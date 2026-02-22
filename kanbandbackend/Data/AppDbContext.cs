using KanbanBackend.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KanbanBackend.Data
{
    public class AppDbContext : IdentityDbContext<User>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        
        public DbSet<Board> Boards => Set<Board>();
        public DbSet<KanbanList> Lists => Set<KanbanList>();
        public DbSet<Card> Cards => Set<Card>();
        public DbSet<BoardMember> BoardMembers => Set<BoardMember>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<BoardMember>()
                .HasKey(bm => new { bm.BoardId, bm.UserId });

            builder.Entity<Board>()
                .HasOne(b => b.Owner)
                .WithMany()
                .HasForeignKey(b => b.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
