using Microsoft.EntityFrameworkCore;
using GameBackendAPI.Models;

namespace GameBackendAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<CharacterClass> CharacterClasses => Set<CharacterClass>();
        public DbSet<Character> Characters => Set<Character>();
        public DbSet<TopupPackage> TopupPackages => Set<TopupPackage>();
        public DbSet<TopupOrder> TopupOrders => Set<TopupOrder>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Role>().HasIndex(r => r.Name).IsUnique();
            modelBuilder.Entity<CharacterClass>().HasIndex(c => c.Name).IsUnique();
            modelBuilder.Entity<Account>().HasIndex(a => a.AccountCode).IsUnique();
            modelBuilder.Entity<Account>().HasIndex(a => a.Username).IsUnique();

            modelBuilder.Entity<TopupOrder>()
                .HasOne(o => o.Account)
                .WithMany(a => a.UserOrders)
                .HasForeignKey(o => o.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TopupOrder>()
                .HasOne(o => o.ProcessedBy)
                .WithMany(a => a.ProcessedOrders)
                .HasForeignKey(o => o.ProcessedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TopupOrder>()
                .HasOne(o => o.TopupPackage)
                .WithMany(p => p.TopupOrders)
                .HasForeignKey(o => o.PackageId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Character>()
                .HasOne(c => c.Account)
                .WithMany(a => a.Characters)
                .HasForeignKey(c => c.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Character>()
                .HasOne(c => c.CharacterClass)
                .WithMany(cc => cc.Characters)
                .HasForeignKey(c => c.ClassId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TopupOrder>()
                .Property(o => o.Status)
                .HasConversion<string>();

            // Seed Data bắt buộc
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "Admin" },
                new Role { Id = 2, Name = "Player" }
            );

            modelBuilder.Entity<CharacterClass>().HasData(
                new CharacterClass { Id = 1, Name = "Warrior", BaseHp = 150, BaseAttack = 12, BaseDefense = 10, HpPerLevel = 20, AttackPerLevel = 3, DefensePerLevel = 3 },
                new CharacterClass { Id = 2, Name = "Mage", BaseHp = 90, BaseAttack = 18, BaseDefense = 4, HpPerLevel = 10, AttackPerLevel = 5, DefensePerLevel = 1 },
                new CharacterClass { Id = 3, Name = "Archer", BaseHp = 110, BaseAttack = 15, BaseDefense = 6, HpPerLevel = 14, AttackPerLevel = 4, DefensePerLevel = 2 }
            );

            modelBuilder.Entity<TopupPackage>().HasData(
                new TopupPackage { Id = 1, Name = "Gói Đồng", Price = 20000, Xu = 200, BonusXu = 0, IsActive = true },
                new TopupPackage { Id = 2, Name = "Gói Bạc", Price = 50000, Xu = 500, BonusXu = 25, IsActive = true },
                new TopupPackage { Id = 3, Name = "Gói Vàng", Price = 100000, Xu = 1000, BonusXu = 100, IsActive = true },
                new TopupPackage { Id = 4, Name = "Gói Kim Cương", Price = 200000, Xu = 2000, BonusXu = 300, IsActive = true }
            );
        }
    }
}
