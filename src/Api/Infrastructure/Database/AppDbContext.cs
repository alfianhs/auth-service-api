using AuthService.Api.Common.Entities;
using AuthService.Api.Modules.Auth.Entities;
using AuthService.Api.Modules.Users.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Api.Infrastructure.Database;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Auto Create index DeletedAt for all entities that inherit from BaseEntity
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                var deletedAtProp = entityType.FindProperty("DeletedAt");
                if (deletedAtProp != null)
                {
                    modelBuilder.Entity(entityType.ClrType)
                        .HasIndex("DeletedAt")
                        .HasDatabaseName($"IX_{entityType.ClrType.Name}_DeletedAt");
                }
            }
        }

        // Configure EmailVerification
        modelBuilder.Entity<EmailVerification>()
            .HasIndex(e => e.Token)
            .IsUnique()
            .HasDatabaseName("IX_EmailVerifications_Token");

        // Configure RefreshToken
        modelBuilder.Entity<RefreshToken>()
            .HasIndex(r => r.Token)
            .IsUnique()
            .HasDatabaseName("IX_RefreshTokens_Token");

        // Configure PasswordReset
        modelBuilder.Entity<PasswordReset>()
            .HasIndex(p => p.Token)
            .IsUnique()
            .HasDatabaseName("IX_PasswordResets_Token");
    }

    public DbSet<User> Users { get; set; }
    public DbSet<EmailVerification> EmailVerifications { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<PasswordReset> PasswordResets { get; set; }
}