using Fitplete.Domain.Account;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Persistence;

public sealed class FitpleteDbContext : DbContext
{
    public FitpleteDbContext(
        DbContextOptions<FitpleteDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<RefreshSession> RefreshSessions { get; set; } = null!;


    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(user => user.Id);

            entity.Property(user => user.Id)
                .ValueGeneratedNever();

            entity.Property(user => user.UserName)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(user => user.Email)
                .HasMaxLength(254)
                .IsRequired();

            entity.HasIndex(user => user.Email)
                .IsUnique();

            entity.Property(user => user.PasswordHash)
                .IsRequired();

            entity.Property(user => user.BirthDate)
                .HasColumnType("date");

            entity.Property(user => user.Gender)
                .HasMaxLength(50);

            entity.Property(user => user.HeightCm)
                .HasPrecision(6, 2);

            entity.Property(user => user.WeightKg)
                .HasPrecision(6, 2);

            entity.Property(user => user.CreatedAtUtc)
                .HasColumnType("datetime2");



            modelBuilder.Entity<RefreshSession>(entity =>
            {
                entity.ToTable("RefreshSessions");

                entity.HasKey(session => session.Id);

                entity.Property(session => session.Id)
                    .ValueGeneratedNever();

                entity.Property(session => session.UserId)
                    .IsRequired();

                entity.Property(session => session.TokenHash)
                    .HasMaxLength(64)
                    .IsUnicode(false)
                    .IsRequired();

                entity.HasIndex(session => session.TokenHash)
                    .IsUnique();

                entity.Property(session => session.CreatedAtUtc)
                    .HasColumnType("datetime2");

                entity.Property(session => session.ExpiresAtUtc)
                    .HasColumnType("datetime2");

                entity.Property(session => session.RevokedAtUtc)
                    .HasColumnType("datetime2");

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(session => session.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

        });
    }
}
