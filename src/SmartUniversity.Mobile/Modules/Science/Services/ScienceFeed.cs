using SmartUniversity.Mobile.Core.Authentication;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Science.Models;

namespace SmartUniversity.Mobile.Modules.Science.Services;

public sealed record ScienceSnapshot<T>(T? Value, bool IsOffline, string? Notice);

public sealed class ScienceFeed
{
    private readonly ScienceApiService _api;
    private readonly ScienceCache _cache;
    private readonly AuthSession _session;

    public ScienceFeed(ScienceApiService api, ScienceCache cache, AuthSession session)
    {
        _api = api;
        _cache = cache;
        _session = session;
    }

    public async Task<ScienceSnapshot<ScienceStatistics>> SummaryAsync(CancellationToken cancellationToken = default)
    {
        var userId = _session.UserId;
        try
        {
            var statistics = await _api.StatisticsAsync(cancellationToken);
            if (userId is not null && statistics is not null)
            {
                await _cache.SaveSummaryAsync(userId, statistics);
            }

            return new ScienceSnapshot<ScienceStatistics>(statistics, false, null);
        }
        catch (ApiException ex)
        {
            var cached = userId is null ? null : await _cache.ReadSummaryAsync(userId);
            var notice = cached is null
                ? "Сервис научной деятельности недоступен. " + ex.Message
                : "Сервис недоступен. Показаны сохранённые данные.";
            return new ScienceSnapshot<ScienceStatistics>(cached, true, notice);
        }
    }

    public async Task<ScienceSnapshot<IReadOnlyList<ScienceWork>>> ListAsync(string? search, int? year, string? type, CancellationToken cancellationToken = default)
    {
        var userId = _session.UserId;
        var unfiltered = string.IsNullOrWhiteSpace(search) && year is null && string.IsNullOrWhiteSpace(type);
        try
        {
            var page = await _api.ListAsync(search, year, type, cancellationToken);
            var items = (IReadOnlyList<ScienceWork>)(page?.Items ?? []);
            if (userId is not null && unfiltered)
            {
                await _cache.SaveListAsync(userId, items);
            }

            return new ScienceSnapshot<IReadOnlyList<ScienceWork>>(items, false, null);
        }
        catch (ApiException ex)
        {
            var cached = userId is null ? null : await _cache.ReadListAsync(userId);
            if (cached is null)
            {
                return new ScienceSnapshot<IReadOnlyList<ScienceWork>>(null, true, ex.Message);
            }

            IEnumerable<ScienceWork> filtered = cached;
            if (!string.IsNullOrWhiteSpace(search))
            {
                filtered = filtered.Where(item =>
                    item.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || item.Authors.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || (item.Doi?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (item.Edn?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            if (year is int selectedYear)
            {
                filtered = filtered.Where(item => item.Year == selectedYear);
            }

            if (!string.IsNullOrWhiteSpace(type))
            {
                filtered = filtered.Where(item => item.TypeCode == type);
            }

            return new ScienceSnapshot<IReadOnlyList<ScienceWork>>(filtered.ToList(), true, "Сервис недоступен. Показаны сохранённые данные.");
        }
    }

    public async Task<ScienceSnapshot<ScienceWorkDetails>> DetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var userId = _session.UserId;
        try
        {
            var details = await _api.GetAsync(id, cancellationToken);
            if (userId is not null && details is not null)
            {
                await _cache.SaveDetailsAsync(userId, details);
            }

            return new ScienceSnapshot<ScienceWorkDetails>(details, false, null);
        }
        catch (ApiException ex)
        {
            var cached = userId is null ? null : await _cache.ReadDetailsAsync(userId, id);
            if (cached is not null)
            {
                return new ScienceSnapshot<ScienceWorkDetails>(cached, true, "Сервис недоступен. Показана сохранённая карточка.");
            }

            var list = userId is null ? null : await _cache.ReadListAsync(userId);
            var item = list?.FirstOrDefault(work => work.Id == id);
            if (item is null)
            {
                return new ScienceSnapshot<ScienceWorkDetails>(null, true, ex.Message);
            }

            return new ScienceSnapshot<ScienceWorkDetails>(new ScienceWorkDetails
            {
                Id = item.Id,
                Title = item.Title,
                TypeCode = item.TypeCode,
                TypeName = item.TypeName,
                Year = item.Year,
                Journal = item.Journal,
                Doi = item.Doi,
                Edn = item.Edn,
                IsFavorite = item.IsFavorite,
                CitationCount = item.CitationCount,
                SourceLabel = item.SourceLabel
            }, true, "Полная карточка ещё не сохранена на устройстве.");
        }
    }
}
