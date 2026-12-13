using Microsoft.EntityFrameworkCore;
using MindMoney.Core.Models;

namespace MindMoney.Infrastructure.Data;

public sealed class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<SavingsGoal> Goals => Set<SavingsGoal>();
    public DbSet<GoalContribution> GoalContributions => Set<GoalContribution>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Username).HasMaxLength(32).IsRequired();
            entity.Property(u => u.NormalizedUsername).HasMaxLength(32).IsRequired();
            entity.Property(u => u.DisplayName).HasMaxLength(60).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
            entity.HasIndex(u => u.NormalizedUsername).IsUnique();
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Name).HasMaxLength(80).IsRequired();
            entity.Property(a => a.Color).HasMaxLength(9).IsRequired();
            entity.Property(a => a.StartingBalance).HasPrecision(18, 2);
            entity.HasIndex(a => a.UserId);
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(a => a.Transactions)
                .WithOne(t => t.Account)
                .HasForeignKey(t => t.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(80).IsRequired();
            entity.Property(c => c.Icon).HasMaxLength(8).IsRequired();
            entity.Property(c => c.Color).HasMaxLength(9).IsRequired();
            entity.HasIndex(c => new { c.UserId, c.Name }).IsUnique();
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(c => c.Transactions)
                .WithOne(t => t.Category)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(c => c.Budgets)
                .WithOne(b => b.Category)
                .HasForeignKey(b => b.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("Transactions");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Amount).HasPrecision(18, 2);
            entity.Property(t => t.Note).HasMaxLength(200);
            entity.HasIndex(t => new { t.UserId, t.Date });
            entity.HasIndex(t => t.CategoryId);
            entity.HasIndex(t => t.AccountId);
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Budget>(entity =>
        {
            entity.ToTable("Budgets");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Limit).HasPrecision(18, 2);
            entity.HasIndex(b => new { b.UserId, b.CategoryId, b.Month }).IsUnique();
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SavingsGoal>(entity =>
        {
            entity.ToTable("Goals");
            entity.HasKey(g => g.Id);
            entity.Property(g => g.Name).HasMaxLength(80).IsRequired();
            entity.Property(g => g.TargetAmount).HasPrecision(18, 2);
            entity.Property(g => g.SavedAmount).HasPrecision(18, 2);
            entity.Property(g => g.Icon).HasMaxLength(8).IsRequired();
            entity.Property(g => g.Color).HasMaxLength(9).IsRequired();
            entity.HasIndex(g => g.UserId);
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(g => g.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(g => g.Contributions)
                .WithOne(c => c.Goal)
                .HasForeignKey(c => c.GoalId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GoalContribution>(entity =>
        {
            entity.ToTable("GoalContributions");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Amount).HasPrecision(18, 2);
            entity.Property(c => c.Note).HasMaxLength(200);
            entity.HasIndex(c => new { c.UserId, c.Date });
            entity.HasIndex(c => c.GoalId);
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
