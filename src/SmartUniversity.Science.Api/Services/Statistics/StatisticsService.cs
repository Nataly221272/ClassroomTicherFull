using Microsoft.EntityFrameworkCore;
using SmartUniversity.Science.Api.Data;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Models;
using SmartUniversity.Science.Api.Services.Publications;

namespace SmartUniversity.Science.Api.Services.Statistics;

public sealed class StatisticsService
{
    public const string CoauthorDefinition =
        "Число различных авторов, указанных не первыми. Связь преподавателя с конкретной карточкой автора не хранится, поэтому преподаватель может попасть в это число, если он не первый автор.";

    private readonly ScienceDbContext _db;

    public StatisticsService(ScienceDbContext db) => _db = db;

    public async Task<StatisticsDto> GetAsync(string teacherId, int? yearFrom, int? yearTo, string? source, CancellationToken cancellationToken)
    {
        var links = await LoadAsync(teacherId, cancellationToken);
        var active = links.Where(x => !x.Publication.IsDeleted).ToList();
        var period = active.Where(x => InPeriod(x.Publication, yearFrom, yearTo)).ToList();
        var citations = active.SelectMany(x => x.Publication.Citations).ToList();
        var chosen = ChooseSource(source, citations);
        var hirschSet = yearFrom is null && yearTo is null ? active : period;
        var hirsch = Hirsch(hirschSet, chosen);
        if (yearFrom is not null || yearTo is not null)
        {
            hirsch = hirsch with
            {
                Message = hirsch.Message + " В расчёт вошли только публикации выбранного периода, это не пожизненный показатель."
            };
        }

        var currentYear = DateTime.UtcNow.Year;
        var official = await LatestOfficialAsync(teacherId, chosen, cancellationToken);
        return new StatisticsDto
        {
            TotalPublications = active.Count,
            CurrentYearPublications = active.Count(x => x.Publication.PublicationYear == currentYear),
            PeriodPublications = period.Count,
            PeriodFrom = yearFrom,
            PeriodTo = yearTo,
            ArticleCount = Count(period, "Article", "CollectionArticle"),
            MonographCount = Count(period, "Monograph", "MonographChapter"),
            TextbookCount = Count(period, "Textbook"),
            StudyGuideCount = Count(period, "StudyGuide", "MethodicalGuide", "MethodicalRecommendations"),
            ConferenceCount = Count(period, "Conference", "Abstract"),
            WithDoi = period.Count(x => x.Publication.DoiNormalized is not null),
            WithEdn = period.Count(x => x.Publication.EdnNormalized is not null),
            PublicationsWithoutYear = period.Count(x => x.Publication.PublicationYear is null),
            DistinctAuthorCount = period.SelectMany(x => x.Publication.Authors).Select(x => x.AuthorId).Distinct().Count(),
            CoauthorCount = period.SelectMany(x => x.Publication.Authors).Where(x => x.AuthorOrder > 1).Select(x => x.AuthorId).Distinct().Count(),
            CoauthorDefinition = CoauthorDefinition,
            ByIndex = period
                .SelectMany(x => x.Publication.Indexing.Where(index => index.Status == "Confirmed"))
                .GroupBy(x => x.IndexType)
                .ToDictionary(x => ScienceCodes.IndexLabel(x.Key), x => x.Select(index => index.PublicationId).Distinct().Count()),
            CitationSum = Sum(hirschSet, chosen),
            CitationSource = chosen,
            CitationSourceLabel = ScienceCodes.SourceLabel(chosen),
            Hirsch = ToDto(hirsch, chosen),
            OfficialHirsch = official?.HIndex is null ? null : new HirschDto
            {
                HIndex = official.HIndex,
                IsReliable = true,
                IsPreliminary = false,
                KnownCount = official.PublicationCount ?? 0,
                TotalCount = official.PublicationCount ?? 0,
                Message = "Официальный показатель, сохранённый как внешний. Science Service его не пересчитывал и не запрашивал сайт источника.",
                Origin = MetricOrigin.External,
                SourceType = official.SourceType,
                SourceLabel = ScienceCodes.SourceLabel(official.SourceType)
            },
            DataUpdatedAt = LatestChange(active),
            Years = active
                .Where(x => x.Publication.PublicationYear is int)
                .GroupBy(x => x.Publication.PublicationYear!.Value)
                .OrderBy(x => x.Key)
                .Select(x => new YearPointDto { Year = x.Key, Count = x.Count() })
                .ToList(),
            Types = period
                .GroupBy(x => x.Publication.PublicationType)
                .OrderBy(x => x.Key.SortOrder)
                .Select(x => new TypePointDto { Code = x.Key.Code, Name = x.Key.Name, Count = x.Count() })
                .ToList(),
            CitationTrend = Trend(active, chosen, static snapshot => snapshot.Sum),
            HirschTrend = Trend(active, chosen, static snapshot => snapshot.Hirsch)
        };
    }

    public async Task<IReadOnlyList<YearPointDto>> YearsAsync(string teacherId, CancellationToken cancellationToken)
    {
        var statistics = await GetAsync(teacherId, null, null, null, cancellationToken);
        return statistics.Years;
    }

    public async Task<IReadOnlyList<TypePointDto>> TypesAsync(string teacherId, int? yearFrom, int? yearTo, CancellationToken cancellationToken)
    {
        var statistics = await GetAsync(teacherId, yearFrom, yearTo, null, cancellationToken);
        return statistics.Types;
    }

    public async Task<MetricsDto> MetricsAsync(string teacherId, string? source, CancellationToken cancellationToken)
    {
        var statistics = await GetAsync(teacherId, null, null, source, cancellationToken);
        var official = await _db.ScientificMetrics.AsNoTracking()
            .Where(x => x.TeacherId == teacherId && x.Origin == MetricOrigin.External)
            .OrderByDescending(x => x.MeasuredAt)
            .ToListAsync(cancellationToken);
        var latest = official
            .GroupBy(x => x.SourceType)
            .Select(x => x.First())
            .Select(ToMetric)
            .ToList();
        return new MetricsDto { Local = statistics.Hirsch, Official = latest };
    }

    public async Task<ServiceResult<MetricDto>> SaveOfficialAsync(string teacherId, SaveMetricRequest request, CancellationToken cancellationToken)
    {
        var source = ScienceCodes.Source(request.SourceType);
        if (source is null)
        {
            return ServiceResult<MetricDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", "Укажите известный источник показателя.");
        }

        if (request.PublicationCount is null && request.CitationCount is null && request.HIndex is null)
        {
            return ServiceResult<MetricDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", "Нужен хотя бы один показатель. Неизвестное значение не заменяется нулём.");
        }

        if (request.PublicationCount is < 0 || request.CitationCount is < 0 || request.HIndex is < 0)
        {
            return ServiceResult<MetricDto>.Fail(StatusCodes.Status400BadRequest, "Некорректные данные", "Показатель не может быть отрицательным.");
        }

        var metric = new ScientificMetric
        {
            Id = Guid.NewGuid(),
            TeacherId = teacherId,
            SourceType = source,
            Origin = MetricOrigin.External,
            PublicationCount = request.PublicationCount,
            CitationCount = request.CitationCount,
            HIndex = request.HIndex,
            MeasuredAt = request.MeasuredAt is DateTime measured ? ScienceClock(measured) : DateTime.UtcNow
        };
        _db.ScientificMetrics.Add(metric);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<MetricDto>.Created(ToMetric(metric));
    }

    private async Task<List<TeacherPublication>> LoadAsync(string teacherId, CancellationToken cancellationToken)
    {
        return await _db.TeacherPublications
            .AsNoTracking()
            .Include(x => x.Publication).ThenInclude(x => x.PublicationType)
            .Include(x => x.Publication).ThenInclude(x => x.Authors)
            .Include(x => x.Publication).ThenInclude(x => x.Citations)
            .Include(x => x.Publication).ThenInclude(x => x.Indexing)
            .Where(x => x.TeacherId == teacherId)
            .ToListAsync(cancellationToken);
    }

    private async Task<ScientificMetric?> LatestOfficialAsync(string teacherId, string source, CancellationToken cancellationToken)
    {
        return await _db.ScientificMetrics.AsNoTracking()
            .Where(x => x.TeacherId == teacherId && x.SourceType == source && x.Origin == MetricOrigin.External)
            .OrderByDescending(x => x.MeasuredAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static string ChooseSource(string? requested, IReadOnlyList<CitationHistory> citations)
    {
        if (!string.IsNullOrWhiteSpace(requested) && ScienceCodes.Source(requested) is string chosen)
        {
            return chosen;
        }

        if (citations.Any(x => x.SourceType == ScienceCodes.ELibrary))
        {
            return ScienceCodes.ELibrary;
        }

        return citations.GroupBy(x => x.SourceType).OrderByDescending(x => x.Count()).Select(x => x.Key).FirstOrDefault() ?? ScienceCodes.ELibrary;
    }

    private static bool InPeriod(Publication publication, int? from, int? to)
    {
        if (from is null && to is null)
        {
            return true;
        }

        if (publication.PublicationYear is not int year)
        {
            return false;
        }

        return (from is null || year >= from) && (to is null || year <= to);
    }

    private static int Count(IEnumerable<TeacherPublication> links, params string[] codes)
        => links.Count(x => codes.Contains(x.Publication.PublicationType.Code));

    private static int? Sum(IEnumerable<TeacherPublication> links, string source)
    {
        var values = links.Select(x => Latest(x.Publication, source)).Where(x => x is not null).Select(x => x!.Value).ToList();
        return values.Count == 0 ? null : values.Sum();
    }

    private static HirschResult Hirsch(IReadOnlyList<TeacherPublication> links, string source)
        => HirschIndex.Calculate(links.Select(x => Latest(x.Publication, source)).ToList());

    private static int? Latest(Publication publication, string source)
    {
        var row = publication.Citations.Where(x => x.SourceType == source).OrderByDescending(x => x.MeasuredAt).FirstOrDefault();
        return row?.CitationCount;
    }

    private static HirschDto ToDto(HirschResult result, string source) => new()
    {
        HIndex = result.HIndex,
        IsReliable = result.IsReliable,
        IsPreliminary = result.IsPreliminary,
        KnownCount = result.KnownCount,
        TotalCount = result.TotalCount,
        Message = result.Message,
        Origin = MetricOrigin.Calculated,
        SourceType = source,
        SourceLabel = ScienceCodes.SourceLabel(source)
    };

    private static DateTime? LatestChange(IEnumerable<TeacherPublication> links)
    {
        DateTime? max = null;
        foreach (var link in links)
        {
            Consider(ref max, link.UpdatedAt);
            Consider(ref max, link.Publication.UpdatedAt);
            foreach (var citation in link.Publication.Citations)
            {
                Consider(ref max, citation.MeasuredAt);
            }
        }

        return max;
    }

    private static void Consider(ref DateTime? max, DateTime value)
    {
        if (max is null || value > max)
        {
            max = value;
        }
    }

    private static List<TrendPointDto> Trend(IReadOnlyList<TeacherPublication> links, string source, Func<Snapshot, int?> value)
    {
        var years = links.SelectMany(x => x.Publication.Citations.Where(c => c.SourceType == source).Select(c => c.MeasuredAt.Year)).Distinct().OrderBy(x => x).ToList();
        var points = new List<TrendPointDto>();
        foreach (var year in years)
        {
            var counts = links.Select(link =>
            {
                var row = link.Publication.Citations
                    .Where(citation => citation.SourceType == source && citation.MeasuredAt.Year <= year)
                    .OrderByDescending(citation => citation.MeasuredAt)
                    .FirstOrDefault();
                return row?.CitationCount;
            }).ToList();
            var known = counts.Where(x => x is not null).Select(x => x!.Value).ToList();
            var snapshot = new Snapshot(known.Count == 0 ? null : known.Sum(), known.Count == 0 ? null : HirschIndex.Calculate(counts).HIndex);
            points.Add(new TrendPointDto { Year = year, Value = value(snapshot), KnownCount = known.Count });
        }

        return points;
    }

    private static MetricDto ToMetric(ScientificMetric metric) => new()
    {
        Id = metric.Id,
        SourceType = metric.SourceType,
        SourceLabel = ScienceCodes.SourceLabel(metric.SourceType),
        Origin = metric.Origin,
        PublicationCount = metric.PublicationCount,
        CitationCount = metric.CitationCount,
        HIndex = metric.HIndex,
        MeasuredAt = metric.MeasuredAt
    };

    private static DateTime ScienceClock(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private readonly record struct Snapshot(int? Sum, int? Hirsch);
}
