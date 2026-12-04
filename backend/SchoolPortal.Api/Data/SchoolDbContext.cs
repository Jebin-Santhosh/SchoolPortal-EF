using Microsoft.EntityFrameworkCore;
using SchoolPortal.Api.Entities;

namespace SchoolPortal.Api.Data;

public class SchoolDbContext : DbContext
{
    public SchoolDbContext(DbContextOptions<SchoolDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Mark> Marks => Set<Mark>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.DateOfBirth).HasColumnType("date");
            e.Property(u => u.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne<User>().WithMany().HasForeignKey(u => u.ReviewedBy).OnDelete(DeleteBehavior.NoAction);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Users_Designation", "[Designation] IN ('Admin', 'Teacher', 'Student')");
                t.HasCheckConstraint("CK_Users_Status", "[Status] IN ('Pending', 'Approved', 'Rejected')");
            });
        });

        b.Entity<Subject>(e =>
        {
            e.HasIndex(s => s.SubjectName).IsUnique();
            e.HasData(
                new Subject { SubjectId = 1, SubjectName = "Mathematics" },
                new Subject { SubjectId = 2, SubjectName = "Physics" },
                new Subject { SubjectId = 3, SubjectName = "Chemistry" },
                new Subject { SubjectId = 4, SubjectName = "English" },
                new Subject { SubjectId = 5, SubjectName = "Computer Science" });
        });

        b.Entity<Mark>(e =>
        {
            e.HasIndex(m => new { m.StudentId, m.SubjectId }).IsUnique();
            e.Property(m => m.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(m => m.Student).WithMany().HasForeignKey(m => m.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(m => m.Teacher).WithMany().HasForeignKey(m => m.EnteredBy).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(m => m.Subject).WithMany().HasForeignKey(m => m.SubjectId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Marks_Score", "[Score] BETWEEN 0 AND 100"));
        });

        b.Entity<RefreshToken>(e =>
        {
            e.Property(r => r.TokenHash).HasMaxLength(64).IsFixedLength().IsUnicode(false);
            e.Property(r => r.ReplacedByHash).HasMaxLength(64).IsFixedLength().IsUnicode(false);
            e.Property(r => r.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(r => r.TokenHash).IsUnique();
            e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}