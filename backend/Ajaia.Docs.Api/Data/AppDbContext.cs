using Microsoft.EntityFrameworkCore;

namespace Ajaia.Docs.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const int MaxTitleLength = 200;

    public DbSet<User> Users => Set<User>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentShare> DocumentShares => Set<DocumentShare>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(100);
            user.Property(u => u.Email).HasMaxLength(254);
            user.HasIndex(u => u.Email).IsUnique();
        });

        model.Entity<Document>(document =>
        {
            document.Property(d => d.Title).HasMaxLength(MaxTitleLength);
            document.Property(d => d.ContentJson).HasColumnType("jsonb");
            // Deleting a person must never silently delete their documents.
            document.HasOne(d => d.Owner).WithMany().HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
            document.HasIndex(d => new { d.OwnerId, d.UpdatedAt });
        });

        model.Entity<DocumentShare>(share =>
        {
            // The composite key makes duplicate shares impossible.
            share.HasKey(s => new { s.DocumentId, s.UserId });
            share.Property(s => s.Permission).HasConversion<string>().HasMaxLength(20);
            share.HasOne<Document>().WithMany(d => d.Shares).HasForeignKey(s => s.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            share.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            share.HasIndex(s => s.UserId);
        });
    }
}
