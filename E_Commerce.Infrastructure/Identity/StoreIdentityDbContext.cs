using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Identity;

/// <summary>Identity database (users, roles, addresses, refresh tokens). Pooled as well.</summary>
public sealed class StoreIdentityDbContext(DbContextOptions<StoreIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(b =>
        {
            b.ToTable("Users");
            b.Property(u => u.DisplayName).HasMaxLength(100).IsRequired();
            b.HasIndex(u => u.DisplayName);
        });
        builder.Entity<IdentityRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");

        builder.Entity<Address>(b =>
        {
            b.ToTable("Addresses");
            b.Property(a => a.FirstName).HasMaxLength(50);
            b.Property(a => a.LastName).HasMaxLength(50);
            b.Property(a => a.Street).HasMaxLength(150);
            b.Property(a => a.City).HasMaxLength(50);
            b.Property(a => a.Country).HasMaxLength(50);
            b.HasOne(a => a.User).WithOne(u => u.Address).HasForeignKey<Address>(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RefreshToken>(b =>
        {
            b.ToTable("RefreshTokens");
            b.Property(t => t.TokenHash).HasMaxLength(64).IsUnicode(false).IsRequired();
            b.Property(t => t.ReplacedByTokenHash).HasMaxLength(64).IsUnicode(false);
            b.HasIndex(t => t.TokenHash).IsUnique();
            b.HasIndex(t => new { t.UserId, t.ExpiresAt });
            b.HasOne<ApplicationUser>().WithMany(u => u.RefreshTokens).HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
