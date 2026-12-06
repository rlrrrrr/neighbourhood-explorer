using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NeighbourhoodExplorer.Api.Features.Reviews;

namespace NeighbourhoodExplorer.Api.Features.Accounts;

public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    public DbSet<Favorite> Favorites => Set<Favorite>();

    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UserProfile>(entity =>
        {
            entity.ToTable("UserProfile", table =>
                table.HasCheckConstraint("CK_UserProfile_DisplayName_Length", "char_length(\"DisplayName\") BETWEEN 1 AND 80"));

            entity.HasKey(profile => profile.UserId);
            entity.Property(profile => profile.DisplayName).HasMaxLength(80).IsRequired();
            entity.Property(profile => profile.Locale).HasMaxLength(8).IsRequired();
            entity.HasIndex(profile => profile.DeletedAt);

            entity
                .HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<UserProfile>(profile => profile.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Favorite>(entity =>
        {
            entity.ToTable("Favorite", table => table.HasCheckConstraint(
                "CK_Favorite_TargetType",
                "\"TargetType\" IN ('neighborhood', 'place')"));

            entity.HasKey(favorite => new { favorite.UserId, favorite.TargetType, favorite.TargetId });
            entity.Property(favorite => favorite.TargetType).HasMaxLength(32).IsRequired();
            entity.Property(favorite => favorite.TargetId).HasMaxLength(64).IsRequired();
            entity.HasIndex(favorite => new { favorite.UserId, favorite.CreatedAt });

            entity
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(favorite => favorite.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Review>(entity =>
        {
            entity.ToTable("Review", table =>
            {
                table.HasCheckConstraint(
                    "CK_Review_TargetType",
                    "\"TargetType\" IN ('neighborhood', 'place')");
                table.HasCheckConstraint(
                    "CK_Review_Rating",
                    "\"Rating\" BETWEEN 1 AND 5");
                table.HasCheckConstraint(
                    "CK_Review_Body_Length",
                    "char_length(\"Body\") BETWEEN 1 AND 280");
                table.HasCheckConstraint(
                    "CK_Review_Tags_Count",
                    "cardinality(\"Tags\") <= 3");
            });

            entity.HasKey(review => review.Id);
            entity.Property(review => review.TargetType).HasMaxLength(32).IsRequired();
            entity.Property(review => review.TargetId).HasMaxLength(64).IsRequired();
            entity.Property(review => review.Body).HasMaxLength(280).IsRequired();
            entity.Property(review => review.Tags).IsRequired();
            entity.HasIndex(review => new { review.UserId, review.TargetType, review.TargetId }).IsUnique();
            entity.HasIndex(review => new { review.TargetType, review.TargetId, review.IsVisible, review.UpdatedAt });

            entity
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(review => review.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
