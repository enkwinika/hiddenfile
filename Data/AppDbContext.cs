using hiddenfile.Models.Entities;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using hiddenfile.Migrations;

namespace hiddenfile.Data
{
    public class AppDbContext : DbContext
    {
        static AppDbContext()
        {
            // Disable automatic initialization so schema updates run only when explicitly triggered via Admin/MigrateDatabase
            Database.SetInitializer<AppDbContext>(null);
        }

        public AppDbContext()
            : base("DefaultConnection")
        {
        }

        public DbSet<ApplicationUser> Users { get; set; }

        public DbSet<Company> Companies { get; set; }
        public DbSet<Share> Shares { get; set; }
        public DbSet<SharedFile> SharedFiles { get; set; }
        public DbSet<TextShare> TextShares { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {

            // Configure Token as Unique
            modelBuilder.Entity<Share>()
                .Property(s => s.Token)
                .IsRequired()
                .HasMaxLength(32);

            modelBuilder.Entity<Share>()
                .HasIndex(s => s.Token)
                .IsUnique();

            // Configure ApplicationUser and Company relation
            modelBuilder.Entity<ApplicationUser>()
                .HasOptional(u => u.Company)
                .WithMany(c => c.Users)
                .HasForeignKey(u => u.CompanyId);

            // Configure 1-to-1 Share and TextShare
            modelBuilder.Entity<Share>()
                .HasOptional(s => s.TextContent)
                .WithRequired(t => t.Share);
        }
    }
}
