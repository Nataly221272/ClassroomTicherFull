using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Data;

public sealed class ScheduleDbContext : DbContext
{
    public ScheduleDbContext(DbContextOptions<ScheduleDbContext> options)
        : base(options)
    {
    }

    public DbSet<LessonType> LessonTypes => Set<LessonType>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<StudentGroup> StudentGroups => Set<StudentGroup>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<BellSchedule> BellSchedules => Set<BellSchedule>();
    public DbSet<LessonSeries> LessonSeries => Set<LessonSeries>();
    public DbSet<ScheduleSettings> ScheduleSettings => Set<ScheduleSettings>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonGroup> LessonGroups => Set<LessonGroup>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<LessonChangeHistory> LessonChangeHistory => Set<LessonChangeHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<LessonType>(entity =>
        {
            entity.ToTable("LessonTypes");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).UseIdentityByDefaultColumn();
            entity.Property(x => x.Code).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.SortOrder).IsRequired();
            entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            entity.HasIndex(x => x.Code).IsUnique();

            entity.HasData(
                new LessonType { Id = 1, Code = "Lecture", Name = "Лекция", SortOrder = 1, IsActive = true },
                new LessonType { Id = 2, Code = "Practice", Name = "Практика", SortOrder = 2, IsActive = true },
                new LessonType { Id = 3, Code = "Laboratory", Name = "Лабораторная", SortOrder = 3, IsActive = true },
                new LessonType { Id = 4, Code = "Consultation", Name = "Консультация", SortOrder = 4, IsActive = true },
                new LessonType { Id = 5, Code = "Exam", Name = "Экзамен", SortOrder = 5, IsActive = true },
                new LessonType { Id = 6, Code = "Other", Name = "Другое", SortOrder = 6, IsActive = true });
        });

        builder.Entity<Subject>(entity =>
        {
            entity.ToTable("Subjects");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnType("uuid");
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ShortName).HasMaxLength(50);
            entity.Property(x => x.Code).HasMaxLength(32);
            entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            entity.HasIndex(x => x.Code);
        });

        builder.Entity<StudentGroup>(entity =>
        {
            entity.ToTable("StudentGroups", table =>
            {
                table.HasCheckConstraint(
                    "CK_StudentGroups_Course",
                    "\"Course\" IS NULL OR (\"Course\" >= 1 AND \"Course\" <= 6)");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnType("uuid");
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Course).HasColumnType("smallint");
            entity.Property(x => x.Faculty).HasMaxLength(200);
            entity.Property(x => x.Specialty).HasMaxLength(200);
            entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
        });

        builder.Entity<Classroom>(entity =>
        {
            entity.ToTable("Classrooms", table =>
            {
                table.HasCheckConstraint(
                    "CK_Classrooms_Capacity",
                    "\"Capacity\" IS NULL OR \"Capacity\" > 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnType("uuid");
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Building).HasMaxLength(120);
            entity.Property(x => x.Room).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Capacity);
            entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.HasIndex(x => new { x.OwnerUserId, x.Building, x.Room }).IsUnique();
        });

        builder.Entity<BellSchedule>(entity =>
        {
            entity.ToTable("BellSchedule", table =>
            {
                table.HasCheckConstraint("CK_BellSchedule_PairNumber", "\"PairNumber\" > 0");
                table.HasCheckConstraint("CK_BellSchedule_TimeOrder", "\"EndsAt\" > \"StartsAt\"");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).UseIdentityByDefaultColumn();
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.PairNumber).HasColumnType("smallint").IsRequired();
            entity.Property(x => x.StartsAt).HasColumnType("time without time zone").IsRequired();
            entity.Property(x => x.EndsAt).HasColumnType("time without time zone").IsRequired();
            entity.Property(x => x.Name).HasMaxLength(50);
            entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            entity.HasIndex(x => new { x.OwnerUserId, x.PairNumber }).IsUnique();
        });

        builder.Entity<ScheduleSettings>(entity =>
        {
            entity.ToTable("ScheduleSettings");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnType("uuid");
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.AcademicWeekStart).HasColumnType("date").IsRequired();
            entity.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.HasIndex(x => x.OwnerUserId).IsUnique();
        });

        builder.Entity<LessonSeries>(entity =>
        {
            entity.ToTable("LessonSeries", table =>
            {
                table.HasCheckConstraint(
                    "CK_LessonSeries_Repeat",
                    "\"Repeat\" IN ('Weekly', 'Biweekly', 'Numerator', 'Denominator')");
                table.HasCheckConstraint("CK_LessonSeries_TimeOrder", "\"EndTime\" > \"StartTime\"");
                table.HasCheckConstraint(
                    "CK_LessonSeries_Offset",
                    "\"UtcOffsetMinutes\" BETWEEN -840 AND 840");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnType("uuid");
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Repeat).HasMaxLength(32).IsRequired();
            entity.Property(x => x.DaysOfWeek).HasMaxLength(32).IsRequired();
            entity.Property(x => x.ValidFrom).HasColumnType("date").IsRequired();
            entity.Property(x => x.ValidTo).HasColumnType("date").IsRequired();
            entity.Property(x => x.AcademicWeekStart).HasColumnType("date");
            entity.Property(x => x.StartTime).HasColumnType("time without time zone").IsRequired();
            entity.Property(x => x.EndTime).HasColumnType("time without time zone").IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.HasIndex(x => new { x.OwnerUserId, x.ValidFrom });

            entity.HasOne(x => x.BellSchedule)
                .WithMany()
                .HasForeignKey(x => x.BellScheduleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Lesson>(entity =>
        {
            entity.ToTable("Lessons", table =>
            {
                table.HasCheckConstraint(
                    "CK_Lessons_TimeSource",
                    "\"BellScheduleId\" IS NOT NULL OR (\"StartsAt\" IS NOT NULL AND \"EndsAt\" IS NOT NULL)");
                table.HasCheckConstraint(
                    "CK_Lessons_CustomTime",
                    "(\"StartsAt\" IS NULL AND \"EndsAt\" IS NULL) OR (\"StartsAt\" IS NOT NULL AND \"EndsAt\" IS NOT NULL AND \"EndsAt\" > \"StartsAt\")");
                table.HasCheckConstraint(
                    "CK_Lessons_Status",
                    "\"Status\" IN ('Scheduled', 'Cancelled', 'Completed')");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnType("uuid");
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.SubjectId).HasColumnType("uuid").IsRequired();
            entity.Property(x => x.LessonTypeId).IsRequired();
            entity.Property(x => x.ClassroomId).HasColumnType("uuid").IsRequired();
            entity.Property(x => x.LessonDate).HasColumnType("date").IsRequired();
            entity.Property(x => x.StartsAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.EndsAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.Topic).HasMaxLength(300);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.ExternalId).HasMaxLength(128);
            entity.Property(x => x.ImportedAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.ManuallyEditedAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue("Scheduled");
            entity.Property(x => x.SeriesId).HasColumnType("uuid");
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone").IsRequired();

            entity.HasIndex(x => new { x.OwnerUserId, x.LessonDate });
            entity.HasIndex(x => x.SeriesId);
            if (Database.IsNpgsql())
            {
                entity.HasIndex(x => new { x.OwnerUserId, x.ExternalId })
                    .IsUnique()
                    .HasFilter("\"ExternalId\" IS NOT NULL");
            }
            entity.HasIndex(x => x.SubjectId);
            entity.HasIndex(x => x.LessonTypeId);
            entity.HasIndex(x => x.ClassroomId);
            entity.HasIndex(x => x.BellScheduleId);

            entity.HasOne(x => x.Subject)
                .WithMany(x => x.Lessons)
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.LessonType)
                .WithMany(x => x.Lessons)
                .HasForeignKey(x => x.LessonTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Classroom)
                .WithMany(x => x.Lessons)
                .HasForeignKey(x => x.ClassroomId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.BellSchedule)
                .WithMany(x => x.Lessons)
                .HasForeignKey(x => x.BellScheduleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Series)
                .WithMany(x => x.Lessons)
                .HasForeignKey(x => x.SeriesId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<LessonGroup>(entity =>
        {
            entity.ToTable("LessonGroups");
            entity.HasKey(x => new { x.LessonId, x.StudentGroupId });
            entity.Property(x => x.LessonId).HasColumnType("uuid");
            entity.Property(x => x.StudentGroupId).HasColumnType("uuid");
            entity.HasIndex(x => x.StudentGroupId);

            entity.HasOne(x => x.Lesson)
                .WithMany(x => x.LessonGroups)
                .HasForeignKey(x => x.LessonId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.StudentGroup)
                .WithMany(x => x.LessonGroups)
                .HasForeignKey(x => x.StudentGroupId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ImportBatch>(entity =>
        {
            entity.ToTable("ImportBatches", table =>
            {
                table.HasCheckConstraint(
                    "CK_ImportBatches_Status",
                    "\"Status\" IN ('Pending', 'Processing', 'Completed', 'Failed')");
                table.HasCheckConstraint(
                    "CK_ImportBatches_Items",
                    "(\"ItemsTotal\" IS NULL OR \"ItemsTotal\" >= 0) AND (\"ItemsImported\" IS NULL OR \"ItemsImported\" >= 0)");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnType("uuid");
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired().HasDefaultValue("Pending");
            entity.Property(x => x.Source).HasMaxLength(500).IsRequired();
            entity.Property(x => x.SourceType).HasMaxLength(32);
            entity.Property(x => x.IdempotencyKey).HasMaxLength(200);
            entity.Property(x => x.ResultJson).HasColumnType("jsonb");
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.Property(x => x.StartedAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.FinishedAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.ErrorMessage).HasMaxLength(2000);
            entity.HasIndex(x => new { x.OwnerUserId, x.CreatedAt });
            if (Database.IsNpgsql())
            {
                entity.HasIndex(x => new { x.OwnerUserId, x.IdempotencyKey })
                    .IsUnique()
                    .HasFilter("\"IdempotencyKey\" IS NOT NULL");
            }
        });

        builder.Entity<LessonChangeHistory>(entity =>
        {
            entity.ToTable("LessonChangeHistory", table =>
            {
                table.HasCheckConstraint(
                    "CK_LessonChangeHistory_ChangeType",
                    "\"ChangeType\" IN ('Created', 'Updated', 'Rescheduled', 'Cancelled', 'Restored', 'Deleted', 'Imported', 'Completed', 'SeriesUpdated')");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnType("uuid");
            entity.Property(x => x.LessonId).HasColumnType("uuid");
            entity.Property(x => x.RecordedLessonId).HasColumnType("uuid").IsRequired();
            entity.Property(x => x.ImportBatchId).HasColumnType("uuid");
            entity.Property(x => x.OwnerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.ChangeType).HasMaxLength(32).IsRequired();
            entity.Property(x => x.ChangedAt).HasColumnType("timestamp with time zone").IsRequired();
            entity.Property(x => x.Summary).HasMaxLength(500);
            entity.Property(x => x.PreviousValuesJson).HasColumnType("jsonb");
            entity.Property(x => x.NewValuesJson).HasColumnType("jsonb");
            entity.Property(x => x.PayloadJson).HasColumnType("jsonb");
            entity.HasIndex(x => new { x.LessonId, x.ChangedAt });
            entity.HasIndex(x => new { x.RecordedLessonId, x.ChangedAt });
            entity.HasIndex(x => x.ImportBatchId);
            entity.HasIndex(x => x.OwnerUserId);

            entity.HasOne(x => x.Lesson)
                .WithMany(x => x.ChangeHistory)
                .HasForeignKey(x => x.LessonId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.ImportBatch)
                .WithMany(x => x.ChangeHistory)
                .HasForeignKey(x => x.ImportBatchId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
