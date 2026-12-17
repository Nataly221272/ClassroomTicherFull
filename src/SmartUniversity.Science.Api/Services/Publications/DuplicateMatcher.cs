namespace SmartUniversity.Science.Api.Services.Publications;

public readonly record struct SourceKey(string SourceType, string ExternalId);

public sealed record DuplicateRecord(
    Guid Id,
    string? Doi,
    string? Edn,
    string Title,
    int? Year,
    string AuthorsKey,
    string EditionKey,
    IReadOnlyList<SourceKey> Sources);

public sealed record DuplicateQuery(
    string? Doi,
    string? Edn,
    string Title,
    int? Year,
    string AuthorsKey,
    string EditionKey,
    string? SourceType,
    string? ExternalId);

public enum DuplicateOutcome
{
    New,
    Existing,
    Possible,
    Conflict
}

public sealed record DuplicateMatch(DuplicateOutcome Outcome, Guid? PublicationId, string Reason, IReadOnlyList<Guid> RelatedIds);

public static class DuplicateMatcher
{
    public const double SimilarTitleThreshold = 0.8;

    public static DuplicateMatch Find(DuplicateQuery query, IReadOnlyList<DuplicateRecord> records)
    {
        var doiHits = Hits(records, query.Doi, static (record, value) => record.Doi == value);
        var ednHits = Hits(records, query.Edn, static (record, value) => record.Edn == value);
        List<Guid> externalHits = [];
        if (!string.IsNullOrEmpty(query.SourceType) && !string.IsNullOrEmpty(query.ExternalId))
        {
            externalHits = records
                .Where(record => record.Sources.Any(source => source.SourceType == query.SourceType && source.ExternalId == query.ExternalId))
                .Select(record => record.Id)
                .Distinct()
                .ToList();
        }

        if (doiHits.Count > 1 || ednHits.Count > 1 || externalHits.Count > 1)
        {
            return Conflict(Union(doiHits, ednHits, externalHits), "Несколько записей содержат один и тот же устойчивый идентификатор.");
        }

        Guid? doiId = doiHits.Count == 1 ? doiHits[0] : null;
        Guid? ednId = ednHits.Count == 1 ? ednHits[0] : null;
        Guid? externalId = externalHits.Count == 1 ? externalHits[0] : null;

        if (doiId is Guid doi && ednId is Guid edn && doi != edn)
        {
            return Conflict([doi, edn], "DOI и EDN указывают на разные записи. Автоматическое объединение не выполняется.");
        }

        if (doiId is Guid doiMatch)
        {
            var record = records.First(item => item.Id == doiMatch);
            if (!string.IsNullOrEmpty(query.Edn) && !string.IsNullOrEmpty(record.Edn) && record.Edn != query.Edn)
            {
                return Conflict(Union([doiMatch], ednId is null ? [] : [ednId.Value], externalId is null ? [] : [externalId.Value]),
                    "EDN конфликтует с записью, найденной по DOI.");
            }

            if (externalId is Guid other && other != doiMatch)
            {
                return Conflict([doiMatch, other], "Внешний идентификатор указывает на другую запись, чем DOI.");
            }

            return Existing(doiMatch, "Точное совпадение нормализованного DOI.");
        }

        if (ednId is Guid ednMatch)
        {
            var record = records.First(item => item.Id == ednMatch);
            if (!string.IsNullOrEmpty(query.Doi) && !string.IsNullOrEmpty(record.Doi) && record.Doi != query.Doi)
            {
                return Conflict(Union([ednMatch], externalId is null ? [] : [externalId.Value]),
                    "DOI конфликтует с записью, найденной по EDN.");
            }

            if (externalId is Guid other && other != ednMatch)
            {
                return Conflict([ednMatch, other], "Внешний идентификатор указывает на другую запись, чем EDN.");
            }

            return Existing(ednMatch, "Точное совпадение EDN.");
        }

        if (externalId is Guid externalMatch)
        {
            var record = records.First(item => item.Id == externalMatch);
            if (Conflicts(query, record))
            {
                return Conflict([externalMatch], "Внешний идентификатор связан с записью, у которой другие DOI или EDN.");
            }

            return Existing(externalMatch, "Совпадение внешнего идентификатора в рамках одного источника.");
        }

        if (query.Title.Length > 0 && query.Year is not null && query.AuthorsKey.Length > 0 && query.EditionKey.Length > 0)
        {
            var exact = records
                .Where(record => record.Title == query.Title && record.Year == query.Year && record.AuthorsKey == query.AuthorsKey && record.EditionKey == query.EditionKey)
                .ToList();
            var clean = exact.Where(record => !Conflicts(query, record)).ToList();
            if (clean.Count == 1)
            {
                return Existing(clean[0].Id, "Совпадение нормализованного названия, года, авторов и издания.");
            }

            if (clean.Count > 1)
            {
                return Conflict(clean.Select(record => record.Id).ToList(), "Несколько записей с одинаковым названием, годом, авторами и изданием.");
            }

            if (exact.Count > 0)
            {
                return Conflict(exact.Select(record => record.Id).ToList(), "Описание совпало, но устойчивые идентификаторы конфликтуют.");
            }
        }

        var probable = new List<Guid>();
        if (query.Title.Length >= 8)
        {
            foreach (var record in records)
            {
                if (record.Title.Length == 0 || Conflicts(query, record))
                {
                    continue;
                }

                var sameTitle = record.Title == query.Title;
                var similar = sameTitle || BibliographicNormalizer.Jaccard(query.Title, record.Title) >= SimilarTitleThreshold;
                if (!similar)
                {
                    continue;
                }

                var yearsEqual = query.Year is not null && record.Year == query.Year;
                var yearMissing = query.Year is null || record.Year is null;
                if (yearsEqual || (sameTitle && yearMissing))
                {
                    probable.Add(record.Id);
                }
            }
        }

        probable = probable.Distinct().ToList();
        if (probable.Count > 0)
        {
            return new DuplicateMatch(DuplicateOutcome.Possible, probable[0], "Возможное совпадение по названию. Нужна ручная проверка.", probable);
        }

        return new DuplicateMatch(DuplicateOutcome.New, null, "Новая публикация.", []);
    }

    private static bool Conflicts(DuplicateQuery query, DuplicateRecord record)
    {
        if (!string.IsNullOrEmpty(query.Doi) && !string.IsNullOrEmpty(record.Doi) && query.Doi != record.Doi)
        {
            return true;
        }

        if (!string.IsNullOrEmpty(query.Edn) && !string.IsNullOrEmpty(record.Edn) && query.Edn != record.Edn)
        {
            return true;
        }

        return false;
    }

    private static List<Guid> Hits(IReadOnlyList<DuplicateRecord> records, string? value, Func<DuplicateRecord, string, bool> predicate)
    {
        if (string.IsNullOrEmpty(value))
        {
            return [];
        }

        return records.Where(record => predicate(record, value)).Select(record => record.Id).Distinct().ToList();
    }

    private static DuplicateMatch Existing(Guid id, string reason) => new(DuplicateOutcome.Existing, id, reason, [id]);

    private static DuplicateMatch Conflict(IReadOnlyList<Guid> ids, string reason) => new(DuplicateOutcome.Conflict, ids.Count > 0 ? ids[0] : null, reason, ids);

    private static List<Guid> Union(params IReadOnlyList<Guid>[] lists)
        => lists.SelectMany(list => list).Distinct().ToList();
}
