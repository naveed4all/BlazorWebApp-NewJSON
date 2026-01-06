using Microsoft.EntityFrameworkCore;

namespace BlazorWebAppSSR.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

       // public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Apply schema configuration
            modelBuilder.HasDefaultSchema("_wt_iam");

            // Configure User entity
            //modelBuilder.Entity<User>(entity =>
            //{
            //    entity.ToTable("user");
            //    entity.HasKey(e => e.UserId);

            //    entity.HasIndex(e => e.LoginName).IsUnique();
            //    entity.HasIndex(e => e.Email).IsUnique();
            //});
        }
    }
}
