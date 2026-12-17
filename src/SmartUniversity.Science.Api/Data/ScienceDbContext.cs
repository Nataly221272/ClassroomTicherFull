using Microsoft.EntityFrameworkCore;
using SmartUniversity.Science.Api.Models;

namespace SmartUniversity.Science.Api.Data;

public sealed class ScienceDbContext : DbContext
{
    public ScienceDbContext(DbContextOptions<ScienceDbContext> options)
        : base(options)
    {
    }

    public DbSet<PublicationType> PublicationTypes => Set<PublicationType>();
    public DbSet<Journal> Journals => Set<Journal>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Publication> Publications => Set<Publication>();
    public DbSet<PublicationAuthor> PublicationAuthors => Set<PublicationAuthor>();
    public DbSet<TeacherPublication> TeacherPublications => Set<TeacherPublication>();
    public DbSet<PublicationSource> PublicationSources => Set<PublicationSource>();
    public DbSet<CitationHistory> CitationHistory => Set<CitationHistory>();
    public DbSet<PublicationIndexing> PublicationIndexing => Set<PublicationIndexing>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<PublicationChangeHistory> PublicationChangeHistory => Set<PublicationChangeHistory>();
    public DbSet<ScientificMetric> ScientificMetrics => Set<ScientificMetric>();
    public DbSet<DuplicateCandidate> DuplicateCandidates => Set<DuplicateCandidate>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<PublicationType>(entity =>
        {
            entity.ToTable("PublicationTypes");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).UseIdentityByDefaultColumn();
            entity.Property(x => x.Code).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.FieldSet).HasMaxLength(32).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasData(ScienceCodes.TypeSeed.Select(item => new PublicationType
            {
                Id = item.Id,
                Code = item.Code,
                Name = item.Name,
                FieldSet = item.FieldSet,
                SortOrder = item.Id,
                IsActive = true
            }).ToArray());
        });

        builder.Entity<Journal>(entity =>
        {
            entity.ToTable("Journals");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(500).IsRequired();
            entity.Property(x => x.AlternativeName).HasMaxLength(500);
            entity.Property(x => x.Issn).HasMaxLength(32);
            entity.Property(x => x.IssnNormalized).HasMaxLength(16);
            entity.Property(x => x.Eissn).HasMaxLength(32);
            entity.Property(x => x.EissnNormalized).HasMaxLength(16);
            entity.Property(x => x.Publisher).HasMaxLength(300);
            entity.Property(x => x.Country).HasMaxLength(120);
            entity.Property(x => x.Website).HasMaxLength(2000);
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => x.IssnNormalized);
            entity.HasIndex(x => x.EissnNormalized);
        });

        builder.Entity<Author>(entity =>
        {
            entity.ToTable("Authors");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.LastName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.FirstName).HasMaxLength(150);
            entity.Property(x => x.MiddleName).HasMaxLength(150);
            entity.Property(x => x.FullName).HasMaxLength(400).IsRequired();
            entity.Property(x => x.ShortName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.AlternativeName).HasMaxLength(400);
            entity.Property(x => x.Orcid).HasMaxLength(19);
            entity.Property(x => x.ElibraryAuthorId).HasMaxLength(64);
            entity.Property(x => x.SpinCode).HasMaxLength(32);
            entity.Property(x => x.Affiliation).HasMaxLength(500);
            entity.HasIndex(x => x.Orcid);
            entity.HasIndex(x => x.ElibraryAuthorId);
        });

        builder.Entity<Publication>(entity =>
        {
            entity.ToTable("Publications");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.AlternativeTitle).HasMaxLength(1000);
            entity.Property(x => x.Publisher).HasMaxLength(300);
            entity.Property(x => x.PublicationCity).HasMaxLength(200);
            entity.Property(x => x.Country).HasMaxLength(120);
            entity.Property(x => x.Volume).HasMaxLength(64);
            entity.Property(x => x.Issue).HasMaxLength(64);
            entity.Property(x => x.PagesFrom).HasMaxLength(32);
            entity.Property(x => x.PagesTo).HasMaxLength(32);
            entity.Property(x => x.Doi).HasMaxLength(255);
            entity.Property(x => x.DoiNormalized).HasMaxLength(255);
            entity.Property(x => x.Edn).HasMaxLength(64);
            entity.Property(x => x.EdnNormalized).HasMaxLength(64);
            entity.Property(x => x.Isbn).HasMaxLength(32);
            entity.Property(x => x.Issn).HasMaxLength(32);
            entity.Property(x => x.Language).HasMaxLength(16);
            entity.Property(x => x.Abstract).HasMaxLength(8000);
            entity.Property(x => x.Keywords).HasMaxLength(2000);
            entity.Property(x => x.Url).HasMaxLength(2000);
            entity.Property(x => x.CreatedByTeacherId).HasMaxLength(450);
            entity.Property(x => x.ProtectedFields).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone");
            entity.HasOne(x => x.PublicationType).WithMany(x => x.Publications).HasForeignKey(x => x.PublicationTypeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Journal).WithMany(x => x.Publications).HasForeignKey(x => x.JournalId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(x => x.DoiNormalized).IsUnique().HasFilter("\"DoiNormalized\" IS NOT NULL");
            entity.HasIndex(x => x.EdnNormalized).IsUnique().HasFilter("\"EdnNormalized\" IS NOT NULL");
            entity.HasIndex(x => x.PublicationYear);
            entity.HasIndex(x => x.PublicationTypeId);
        });

        builder.Entity<PublicationAuthor>(entity =>
        {
            entity.ToTable("PublicationAuthors");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.PublicationId, x.AuthorId }).IsUnique();
            entity.HasIndex(x => new { x.PublicationId, x.AuthorOrder }).IsUnique();
            entity.HasOne(x => x.Publication).WithMany(x => x.Authors).HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Author).WithMany(x => x.Publications).HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TeacherPublication>(entity =>
        {
            entity.ToTable("TeacherPublications");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TeacherId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.PersonalComment).HasMaxLength(2000);
            entity.Property(x => x.AddedAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.UpdatedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => new { x.TeacherId, x.PublicationId }).IsUnique();
            entity.HasIndex(x => x.TeacherId);
            entity.HasOne(x => x.Publication).WithMany(x => x.Teachers).HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PublicationSource>(entity =>
        {
            entity.ToTable("PublicationSources");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceType).HasMaxLength(32).IsRequired();
            entity.Property(x => x.ExternalId).HasMaxLength(200);
            entity.Property(x => x.ExternalUrl).HasMaxLength(2000);
            entity.Property(x => x.FirstImportedAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.LastImportedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => new { x.SourceType, x.ExternalId }).IsUnique().HasFilter("\"ExternalId\" IS NOT NULL");
            entity.HasOne(x => x.Publication).WithMany(x => x.Sources).HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CitationHistory>(entity =>
        {
            entity.ToTable("CitationHistory");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceType).HasMaxLength(32).IsRequired();
            entity.Property(x => x.MeasuredAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => new { x.PublicationId, x.SourceType, x.MeasuredAt });
            entity.HasOne(x => x.Publication).WithMany(x => x.Citations).HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PublicationIndexing>(entity =>
        {
            entity.ToTable("PublicationIndexing");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.IndexType).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(120);
            entity.Property(x => x.Comment).HasMaxLength(1000);
            entity.Property(x => x.VerifiedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => new { x.PublicationId, x.IndexType }).IsUnique();
            entity.HasOne(x => x.Publication).WithMany(x => x.Indexing).HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ImportBatch>(entity =>
        {
            entity.ToTable("ImportBatches");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TeacherId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.ExternalBatchId).HasMaxLength(200).IsRequired();
            entity.Property(x => x.SourceType).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired();
            entity.Property(x => x.ImportedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => new { x.TeacherId, x.SourceType, x.ExternalBatchId }).IsUnique();
        });

        builder.Entity<PublicationChangeHistory>(entity =>
        {
            entity.ToTable("PublicationChangeHistory");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ChangedBy).HasMaxLength(450).IsRequired();
            entity.Property(x => x.ChangeSource).HasMaxLength(32).IsRequired();
            entity.Property(x => x.ChangedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => x.PublicationId);
            entity.HasOne(x => x.Publication).WithMany(x => x.History).HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ScientificMetric>(entity =>
        {
            entity.ToTable("ScientificMetrics");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TeacherId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.SourceType).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Origin).HasMaxLength(32).IsRequired();
            entity.Property(x => x.MeasuredAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => new { x.TeacherId, x.SourceType, x.MeasuredAt });
        });

        builder.Entity<DuplicateCandidate>(entity =>
        {
            entity.ToTable("DuplicateCandidates");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TeacherId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.ExternalId).HasMaxLength(200);
            entity.Property(x => x.MatchKind).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired();
            entity.Property(x => x.ResolvedBy).HasMaxLength(450);
            entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
            entity.Property(x => x.ResolvedAt).HasColumnType("timestamp with time zone");
            entity.HasIndex(x => new { x.TeacherId, x.Status });
            entity.HasOne(x => x.LeftPublication).WithMany().HasForeignKey(x => x.LeftPublicationId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.RightPublication).WithMany().HasForeignKey(x => x.RightPublicationId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
