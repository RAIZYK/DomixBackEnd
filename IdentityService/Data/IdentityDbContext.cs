using IdentityService.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MassTransit;

namespace IdentityService.Data
{
    public class IdentityDbContext : Microsoft.AspNetCore.Identity.EntityFrameworkCore.IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
    {
        public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options) {}

        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<EmailChallenge> EmailChallenges { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.AddInboxStateEntity();
            builder.AddOutboxMessageEntity();
            builder.AddOutboxStateEntity();
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(x => x.FirstName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(x => x.LastName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(x => x.Email)
                    .IsRequired();

                entity.Property(x => x.NormalizedEmail)
                    .IsRequired();

                entity.HasIndex(x => x.NormalizedEmail)
                    .IsUnique();

                entity.Property(x => x.AvatarUrl)
                    .HasMaxLength(2048);

                entity.Property(x => x.AvatarPublicId)
                    .HasMaxLength(255);
            });

            builder.Entity<RefreshToken>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.TokenHash)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.HasIndex(x => x.TokenHash)
                    .IsUnique();

                entity.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.Property(x => x.RevokedAt)
                    .IsConcurrencyToken();
            });

            builder.Entity<EmailChallenge>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.CodeHash)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(x => new { x.UserId, x.Purpose })
                    .IsUnique()
                    .HasFilter("[UsedAt] IS NULL");

                entity.Property(x => x.UsedAt)
                    .IsConcurrencyToken();

                entity.Property(x => x.Attempts)
                    .IsConcurrencyToken();
            });
        }
    }
}