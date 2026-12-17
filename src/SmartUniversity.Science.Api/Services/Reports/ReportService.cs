using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartUniversity.Science.Api.Configuration;
using SmartUniversity.Science.Api.Data;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Models;
using SmartUniversity.Science.Api.Services.Publications;
using SmartUniversity.Science.Api.Services.Statistics;

namespace SmartUniversity.Science.Api.Services.Reports;

public sealed class ReportService
{
    private readonly ScienceDbContext _db;
    private readonly BibliographyRules _rules;
    private readonly StatisticsService _statistics;

    public ReportService(ScienceDbContext db, IOptions<BibliographyRules> rules, StatisticsService statistics)
    {
        _db = db;
        _rules = rules.Value;
        _statistics = statistics;
    }

    public Task<ServiceResult<byte[]>> BibliographyAsync(string teacherId, ReportRequest request, string format, CancellationToken cancellationToken)
        => RenderAsync(teacherId, request, format, annual: false, cancellationToken);

    public Task<ServiceResult<byte[]>> AnnualAsync(string teacherId, ReportRequest request, CancellationToken cancellationToken)
    {
        var year = request.YearFrom ?? request.YearTo ?? DateTime.UtcNow.Year;
        request.YearFrom = year;
        request.YearTo = year;
        request.Kind = string.IsNullOrWhiteSpace(request.Kind) ? "Annual" : request.Kind;
        var format = string.IsNullOrWhiteSpace(request.Format) ? "docx" : request.Format;
        return RenderAsync(teacherId, request, format, annual: true, cancellationToken);
    }

    private async Task<ServiceResult<byte[]>> RenderAsync(string teacherId, ReportRequest request, string format, bool annual, CancellationToken cancellationToken)
    {
        var normalized = (format ?? "docx").Trim().ToLowerInvariant();
        if (normalized is not ("docx" or "xlsx" or "pdf"))
        {
            return ServiceResult<byte[]>.Fail(StatusCodes.Status400BadRequest, "Некорректный формат", "Формат отчёта: docx, xlsx или pdf.");
        }

        var links = await _db.TeacherPublications
            .AsNoTracking()
            .Include(x => x.Publication).ThenInclude(x => x.PublicationType)
            .Include(x => x.Publication).ThenInclude(x => x.Authors).ThenInclude(x => x.Author)
            .Include(x => x.Publication).ThenInclude(x => x.Journal)
            .Include(x => x.Publication).ThenInclude(x => x.Citations)
            .Include(x => x.Publication).ThenInclude(x => x.Indexing)
            .Where(x => x.TeacherId == teacherId && !x.Publication.IsDeleted)
            .ToListAsync(cancellationToken);

        var selected = request.PublicationIds is { Count: > 0 } ? request.PublicationIds.ToHashSet() : null;
        var typeCodes = request.PublicationTypeCodes?.Select(ScienceCodes.PublicationType).Where(x => x is not null).Select(x => x!).ToHashSet(StringComparer.Ordinal);
        var indexes = request.IndexTypes?.Select(ScienceCodes.Index).Where(x => x is not null).Select(x => x!).ToHashSet(StringComparer.Ordinal);
        var filtered = links.Where(link =>
        {
            if (selected is not null)
            {
                return selected.Contains(link.PublicationId);
            }

            if (!link.IncludeInReports)
            {
                return false;
            }

            if (link.Publication.PublicationYear is int year)
            {
                if (request.YearFrom is int from && year < from)
                {
                    return false;
                }

                if (request.YearTo is int to && year > to)
                {
                    return false;
                }
            }
            else if (request.YearFrom is not null || request.YearTo is not null)
            {
                return false;
            }

            if (typeCodes is { Count: > 0 } && !typeCodes.Contains(link.Publication.PublicationType.Code))
            {
                return false;
            }

            if (indexes is { Count: > 0 } && !link.Publication.Indexing.Any(index => indexes.Contains(index.IndexType) && index.Status == "Confirmed"))
            {
                return false;
            }

            return true;
        }).ToList();

        filtered = (request.Sort ?? "year").ToLowerInvariant() switch
        {
            "title" => filtered.OrderBy(x => x.Publication.Title).ToList(),
            "type" => filtered.OrderBy(x => x.Publication.PublicationType.Name).ThenByDescending(x => x.Publication.PublicationYear).ToList(),
            "added" => filtered.OrderBy(x => x.AddedAt).ToList(),
            "yearasc" => filtered.OrderBy(x => x.Publication.PublicationYear).ThenBy(x => x.Publication.Title).ToList(),
            _ => filtered.OrderByDescending(x => x.Publication.PublicationYear).ThenBy(x => x.Publication.Title).ToList()
        };

        var source = ScienceCodes.Source(request.CitationSource) ?? ScienceCodes.ELibrary;
        var rows = new List<ReportRow>();
        var paragraphs = new List<string>();
        var number = 1;
        foreach (var link in filtered)
        {
            var work = PublicationMapper.ToWork(link.Publication);
            var bibliography = BibliographyFormatter.Format(work, _rules);
            var citation = link.Publication.Citations.Where(x => x.SourceType == source).OrderByDescending(x => x.MeasuredAt).FirstOrDefault();
            rows.Add(new ReportRow
            {
                Number = number,
                Title = link.Publication.Title,
                TypeName = link.Publication.PublicationType.Name,
                Output = BibliographyFormatter.Output(work, _rules),
                Volume = BibliographyFormatter.Volume(work),
                Coauthors = BibliographyFormatter.Coauthors(work.Authors),
                Bibliography = bibliography,
                Authors = string.Join(", ", link.Publication.Authors.OrderBy(x => x.AuthorOrder).Select(x => x.Author.ShortName)),
                Year = link.Publication.PublicationYear,
                Doi = link.Publication.Doi,
                Edn = link.Publication.Edn,
                Journal = link.Publication.Journal?.Name,
                Language = link.Publication.Language,
                Url = link.Publication.Url,
                Citations = citation?.CitationCount,
                CitationSource = citation is null ? null : ScienceCodes.SourceLabel(source),
                Indexing = string.Join(", ", link.Publication.Indexing.Where(x => x.Status == "Confirmed").Select(x => ScienceCodes.IndexLabel(x.IndexType)))
            });
            paragraphs.Add(number + ". " + bibliography);
            number++;
        }

        var statistics = await _statistics.GetAsync(teacherId, request.YearFrom, request.YearTo, source, cancellationToken);
        var header = new List<string>();
        Add(header, request.UniversityName);
        Add(header, request.Faculty);
        Add(header, request.Department);
        Add(header, request.TeacherName);
        Add(header, request.Position);
        var period = Period(request.YearFrom, request.YearTo);
        if (period is not null)
        {
            header.Add("Отчётный период: " + period);
        }

        var summary = new List<string>();
        if (annual)
        {
            summary.Add("Научных публикаций за период: " + statistics.PeriodPublications);
            summary.Add("Статей: " + statistics.ArticleCount);
            summary.Add("Монографий: " + statistics.MonographCount);
            summary.Add("Учебников: " + statistics.TextbookCount);
            summary.Add("Учебных пособий: " + statistics.StudyGuideCount);
            summary.Add("Материалов конференций и тезисов: " + statistics.ConferenceCount);
            summary.Add("С DOI: " + statistics.WithDoi + ". С EDN: " + statistics.WithEdn);
            if (statistics.ByIndex.Count > 0)
            {
                summary.Add("Индексация (подтверждённые категории): " + string.Join(", ", statistics.ByIndex.Select(x => x.Key + " — " + x.Value)));
            }

            summary.Add(statistics.CitationSum is int sum
                ? "Сумма известных цитирований (" + statistics.CitationSourceLabel + "): " + sum
                : "Сумма цитирований (" + statistics.CitationSourceLabel + "): нет известных значений.");
            summary.Add(statistics.Hirsch?.Message ?? "Индекс Хирша не рассчитан.");
            if (statistics.Hirsch?.HIndex is int h)
            {
                summary.Add("Локальный индекс Хирша (" + statistics.CitationSourceLabel + "): " + h);
            }

            if (statistics.OfficialHirsch?.HIndex is int official)
            {
                summary.Add("Официальный индекс Хирша (" + statistics.OfficialHirsch.SourceLabel + "): " + official);
            }
        }

        var table = string.Equals(request.Kind, "Table", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(request.Kind, "Таблица", StringComparison.OrdinalIgnoreCase);
        var model = new ReportModel
        {
            DocumentTitle = annual ? "Годовой научный отчёт" : "Список научных трудов",
            HeaderLines = header,
            SummaryLines = summary,
            UseTable = table && normalized != "xlsx",
            Paragraphs = paragraphs,
            Rows = rows,
            Total = rows.Count,
            Statistics =
            [
                ("Всего публикаций", statistics.TotalPublications.ToString()),
                ("За текущий год", statistics.CurrentYearPublications.ToString()),
                ("За выбранный период", statistics.PeriodPublications.ToString()),
                ("Статей", statistics.ArticleCount.ToString()),
                ("Монографий", statistics.MonographCount.ToString()),
                ("Учебных пособий", statistics.StudyGuideCount.ToString()),
                ("С DOI", statistics.WithDoi.ToString()),
                ("С EDN", statistics.WithEdn.ToString()),
                ("Цитирования (" + statistics.CitationSourceLabel + ")", statistics.CitationSum?.ToString() ?? "нет данных"),
                ("Индекс Хирша", statistics.Hirsch?.HIndex?.ToString() ?? "нет данных"),
                ("Полнота данных Хирша", statistics.Hirsch is null ? "" : statistics.Hirsch.KnownCount + " из " + statistics.Hirsch.TotalCount),
                ("Пояснение", statistics.Hirsch?.Message ?? "")
            ]
        };

        var bytes = normalized switch
        {
            "xlsx" => XlsxReportBuilder.Build(model),
            "pdf" => PdfReportBuilder.Build(model),
            _ => DocxReportBuilder.Build(model)
        };
        return ServiceResult<byte[]>.Ok(bytes);
    }

    private static void Add(List<string> lines, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            lines.Add(value.Trim());
        }
    }

    private static string? Period(int? from, int? to)
    {
        if (from is null && to is null)
        {
            return "весь период";
        }

        if (from is int start && to is int end)
        {
            return start == end ? start.ToString() : start + "–" + end;
        }

        return from is int onlyFrom ? "с " + onlyFrom : "по " + to;
    }
}
