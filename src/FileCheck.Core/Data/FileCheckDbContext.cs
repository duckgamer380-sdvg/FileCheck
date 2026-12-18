using FileCheck.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FileCheck.Core.Data;

/// <summary>
/// Контекст EF Core. Схема БД:
/// ValidationProfiles (1) ──&lt; ValidationRules;
/// ValidationProfiles (1) ──&lt; ValidationRuns (SetNull);
/// ValidationRuns (1) ──&lt; ValidationIssues (Cascade).
/// </summary>
public class FileCheckDbContext : DbContext
{
    public FileCheckDbContext(DbContextOptions<FileCheckDbContext> options)
        : base(options)
    {
    }

    /// <summary>Профили проверки файлов.</summary>
    public DbSet<ValidationProfile> Profiles => Set<ValidationProfile>();

    /// <summary>Правила проверки полей внутри профилей.</summary>
    public DbSet<ValidationRule> Rules => Set<ValidationRule>();

    /// <summary>История проверок файлов.</summary>
    public DbSet<ValidationRun> Runs => Set<ValidationRun>();

    /// <summary>Замечания, найденные при проверках.</summary>
    public DbSet<ValidationIssue> Issues => Set<ValidationIssue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ValidationProfile>(e =>
        {
            e.ToTable("ValidationProfiles");
            e.HasKey(x => x.Id);

            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.RecordElements).HasMaxLength(500);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Format).HasConversion<string>().HasMaxLength(8);

            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UX_ValidationProfiles_Name");
            e.HasIndex(x => x.Format).HasDatabaseName("IX_ValidationProfiles_Format");
        });

        modelBuilder.Entity<ValidationRule>(e =>
        {
            e.ToTable("ValidationRules");
            e.HasKey(x => x.Id);

            e.Property(x => x.FieldName).IsRequired().HasMaxLength(200);
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.Aliases).HasMaxLength(1000);
            e.Property(x => x.DataType).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Pattern).HasMaxLength(500);
            e.Property(x => x.Comment).HasMaxLength(500);
            e.Property(x => x.MinValue).HasPrecision(18, 4);
            e.Property(x => x.MaxValue).HasPrecision(18, 4);

            e.HasOne(x => x.Profile)
                .WithMany(p => p.Rules)
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ValidationRules_ValidationProfiles");

            e.HasIndex(x => x.ProfileId).HasDatabaseName("IX_ValidationRules_ProfileId");
            e.HasIndex(x => x.FieldName).HasDatabaseName("IX_ValidationRules_FieldName");
        });

        modelBuilder.Entity<ValidationRun>(e =>
        {
            e.ToTable("ValidationRuns");
            e.HasKey(x => x.Id);

            e.Property(x => x.FileName).IsRequired().HasMaxLength(260);
            e.Property(x => x.FilePath).HasMaxLength(500);
            e.Property(x => x.FileHash).IsRequired().HasMaxLength(64);
            e.Property(x => x.ProfileName).IsRequired().HasMaxLength(200);
            e.Property(x => x.StructureSummary).HasMaxLength(2000);
            e.Property(x => x.ErrorMessage).HasMaxLength(4000);

            e.Property(x => x.Format).HasConversion<string>().HasMaxLength(8);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(24);

            e.HasOne(x => x.Profile)
                .WithMany()
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_ValidationRuns_ValidationProfiles");

            e.HasIndex(x => x.CheckedAt).HasDatabaseName("IX_ValidationRuns_CheckedAt");
            e.HasIndex(x => x.ProfileId).HasDatabaseName("IX_ValidationRuns_ProfileId");
            e.HasIndex(x => x.FileHash).HasDatabaseName("IX_ValidationRuns_FileHash");
            e.HasIndex(x => x.Status).HasDatabaseName("IX_ValidationRuns_Status");
        });

        modelBuilder.Entity<ValidationIssue>(e =>
        {
            e.ToTable("ValidationIssues");
            e.HasKey(x => x.Id);

            e.Property(x => x.Code).IsRequired().HasMaxLength(60);
            e.Property(x => x.FieldName).HasMaxLength(200);
            e.Property(x => x.Value).HasMaxLength(500);
            e.Property(x => x.Message).IsRequired().HasMaxLength(2000);

            e.Property(x => x.Severity).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Scope).HasConversion<string>().HasMaxLength(16);

            e.HasOne(x => x.Run)
                .WithMany(r => r.Issues)
                .HasForeignKey(x => x.RunId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ValidationIssues_ValidationRuns");

            e.HasIndex(x => x.RunId).HasDatabaseName("IX_ValidationIssues_RunId");
            e.HasIndex(x => x.Severity).HasDatabaseName("IX_ValidationIssues_Severity");
            e.HasIndex(x => x.Code).HasDatabaseName("IX_ValidationIssues_Code");
        });
    }
}
