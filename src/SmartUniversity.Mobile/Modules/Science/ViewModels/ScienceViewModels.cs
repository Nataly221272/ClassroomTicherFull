using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Mobile.Core.Authentication;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Science.Models;
using SmartUniversity.Mobile.Modules.Science.Services;

namespace SmartUniversity.Mobile.Modules.Science.ViewModels;

public partial class ScienceHomeViewModel : ObservableObject
{
    private readonly ScienceFeed _feed;

    [ObservableProperty] private string totalText = "Всего: —";
    [ObservableProperty] private string yearText = "За текущий год: —";
    [ObservableProperty] private string hirschText = "Индекс Хирша: —";
    [ObservableProperty] private string updatedText = "Обновление: —";
    [ObservableProperty] private string? notice;
    [ObservableProperty] private bool isOffline;
    [ObservableProperty] private bool isBusy;

    public ScienceHomeViewModel(ScienceFeed feed) => _feed = feed;

    [RelayCommand]
    private async Task AppearingAsync()
    {
        try
        {
            IsBusy = true;
            var snapshot = await _feed.SummaryAsync();
            IsOffline = snapshot.IsOffline;
            Notice = snapshot.Notice;
            var statistics = snapshot.Value;
            TotalText = "Всего: " + (statistics is null ? "—" : statistics.TotalPublications.ToString(CultureInfo.CurrentCulture));
            YearText = "За текущий год: " + (statistics is null ? "—" : statistics.CurrentYearPublications.ToString(CultureInfo.CurrentCulture));
            HirschText = HirschLine(statistics?.Hirsch);
            UpdatedText = statistics?.DataUpdatedAt is DateTime at
                ? "Обновление: " + at.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.CurrentCulture)
                : "Обновление: нет данных";
        }
        catch (Exception)
        {
            IsOffline = true;
            Notice = "Научная деятельность сейчас недоступна.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand] private Task OpenListAsync() => Shell.Current.GoToAsync(ScienceRoutes.List);
    [RelayCommand] private Task OpenCreateAsync() => Shell.Current.GoToAsync(ScienceRoutes.Create);
    [RelayCommand] private Task OpenStatisticsAsync() => Shell.Current.GoToAsync(ScienceRoutes.Statistics);
    [RelayCommand] private Task OpenReportAsync() => Shell.Current.GoToAsync(ScienceRoutes.Report);
    [RelayCommand] private Task OpenImportsAsync() => Shell.Current.GoToAsync(ScienceRoutes.Imports);
    [RelayCommand] private Task OpenDuplicatesAsync() => Shell.Current.GoToAsync(ScienceRoutes.Duplicates);

    internal static string HirschLine(ScienceHirsch? hirsch)
    {
        if (hirsch?.HIndex is not int value)
        {
            return "Индекс Хирша: нет данных";
        }

        var source = string.IsNullOrWhiteSpace(hirsch.SourceLabel) ? "" : ", " + hirsch.SourceLabel;
        var mark = hirsch.IsPreliminary ? ", предварительный" : "";
        return $"Индекс Хирша: {value}{source}{mark}";
    }
}

public partial class PublicationListViewModel : ObservableObject
{
    private readonly ScienceFeed _feed;
    private readonly ScienceApiService _api;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string yearText = "";
    [ObservableProperty] private string? notice;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool showEmpty;
    [ObservableProperty] private ScienceType? selectedType;

    public ObservableCollection<ScienceWork> Items { get; } = [];
    public ObservableCollection<ScienceType> Types { get; } = [];

    public PublicationListViewModel(ScienceFeed feed, ScienceApiService api)
    {
        _feed = feed;
        _api = api;
        Types.Add(new ScienceType { Code = "", Name = "Все виды" });
        SelectedType = Types[0];
    }

    [RelayCommand]
    private async Task AppearingAsync()
    {
        if (Types.Count == 1)
        {
            try
            {
                var types = await _api.TypesAsync() ?? [];
                foreach (var type in types)
                {
                    Types.Add(type);
                }
            }
            catch (ApiException)
            {
                foreach (var type in FallbackTypes())
                {
                    Types.Add(type);
                }
            }
        }

        await LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            int? year = null;
            if (!string.IsNullOrWhiteSpace(YearText))
            {
                if (!int.TryParse(YearText.Trim(), out var parsed))
                {
                    ErrorMessage = "Год должен быть числом.";
                    return;
                }

                year = parsed;
            }

            var snapshot = await _feed.ListAsync(SearchText, year, string.IsNullOrEmpty(SelectedType?.Code) ? null : SelectedType!.Code);
            Notice = snapshot.Notice;
            Items.Clear();
            foreach (var item in snapshot.Value ?? [])
            {
                Items.Add(item);
            }

            ShowEmpty = Items.Count == 0;
            if (snapshot.Value is null && snapshot.Notice is not null)
            {
                ErrorMessage = snapshot.Notice;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task OpenAsync(ScienceWork? work)
        => work is null ? Task.CompletedTask : Shell.Current.GoToAsync(ScienceRoutes.WithId(ScienceRoutes.Details, work.Id));

    internal static IEnumerable<ScienceType> FallbackTypes() =>
    [
        new() { Code = "Article", Name = "Научная статья" },
        new() { Code = "CollectionArticle", Name = "Статья в сборнике" },
        new() { Code = "Conference", Name = "Материалы конференции" },
        new() { Code = "Abstract", Name = "Тезисы доклада" },
        new() { Code = "Monograph", Name = "Монография" },
        new() { Code = "MonographChapter", Name = "Глава монографии" },
        new() { Code = "Textbook", Name = "Учебник" },
        new() { Code = "StudyGuide", Name = "Учебное пособие" },
        new() { Code = "MethodicalGuide", Name = "Учебно-методическое пособие" },
        new() { Code = "MethodicalRecommendations", Name = "Методические рекомендации" },
        new() { Code = "Patent", Name = "Патент" },
        new() { Code = "SoftwareCertificate", Name = "Свидетельство о регистрации программы" },
        new() { Code = "Dissertation", Name = "Диссертация" },
        new() { Code = "DissertationAbstract", Name = "Автореферат" },
        new() { Code = "Preprint", Name = "Препринт" },
        new() { Code = "Other", Name = "Другие публикации" }
    ];
}

[QueryProperty(nameof(PublicationId), "id")]
public partial class PublicationDetailsViewModel : ObservableObject
{
    private readonly ScienceFeed _feed;
    private readonly ScienceApiService _api;
    private ScienceWorkDetails? _details;

    [ObservableProperty] private string publicationId = "";
    [ObservableProperty] private string title = "";
    [ObservableProperty] private string bibliography = "";
    [ObservableProperty] private string facts = "";
    [ObservableProperty] private string authors = "";
    [ObservableProperty] private string? notice;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool canEdit;
    [ObservableProperty] private bool isFavorite;
    [ObservableProperty] private string favoriteText = "В избранное";

    public PublicationDetailsViewModel(ScienceFeed feed, ScienceApiService api)
    {
        _feed = feed;
        _api = api;
    }

    [RelayCommand]
    private async Task AppearingAsync()
    {
        if (!Guid.TryParse(PublicationId, out var id))
        {
            ErrorMessage = "Публикация не выбрана.";
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            var snapshot = await _feed.DetailsAsync(id);
            Notice = snapshot.Notice;
            _details = snapshot.Value;
            if (_details is null)
            {
                ErrorMessage = snapshot.Notice ?? "Публикация не найдена.";
                return;
            }

            Title = _details.Title;
            Bibliography = string.IsNullOrWhiteSpace(_details.Bibliography) ? "Библиографическое описание появится после загрузки карточки." : _details.Bibliography;
            Authors = _details.Authors.Count == 0 ? "Авторы не указаны" : string.Join(", ", _details.Authors.OrderBy(author => author.AuthorOrder).Select(author => author.FullName));
            var citation = _details.CitationCount is int count ? count.ToString(CultureInfo.CurrentCulture) : "неизвестно";
            Facts = string.Join("\n", new[]
            {
                _details.TypeName,
                _details.Year is int year ? "Год: " + year : "Год не указан",
                string.IsNullOrWhiteSpace(_details.Journal) ? null : "Журнал: " + _details.Journal,
                string.IsNullOrWhiteSpace(_details.Doi) ? null : "DOI: " + _details.Doi,
                string.IsNullOrWhiteSpace(_details.Edn) ? null : "EDN: " + _details.Edn,
                "Цитирования (" + (_details.SourceLabel ?? "источник не выбран") + "): " + citation
            }.Where(line => line is not null));
            CanEdit = _details.CanEdit && !snapshot.IsOffline;
            IsFavorite = _details.IsFavorite;
            FavoriteText = IsFavorite ? "Убрать из избранного" : "В избранное";
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task EditAsync()
        => Guid.TryParse(PublicationId, out var id) ? Shell.Current.GoToAsync(ScienceRoutes.WithId(ScienceRoutes.Edit, id)) : Task.CompletedTask;

    [RelayCommand]
    private async Task FavoriteAsync()
    {
        if (_details is null || !Guid.TryParse(PublicationId, out var id))
        {
            return;
        }

        try
        {
            var updated = await _api.UpdatePersonalAsync(id, new SciencePersonal
            {
                IsFavorite = !IsFavorite,
                IncludeInReports = _details.IncludeInReports,
                PersonalComment = _details.PersonalComment
            });
            if (updated is not null)
            {
                IsFavorite = updated.IsFavorite;
                FavoriteText = IsFavorite ? "Убрать из избранного" : "В избранное";
                _details.IsFavorite = updated.IsFavorite;
            }
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task RemoveAsync()
    {
        if (!Guid.TryParse(PublicationId, out var id))
        {
            return;
        }

        if (!await Shell.Current.DisplayAlertAsync("Личный список", "Убрать публикацию только из вашего списка? Общая библиографическая запись сохранится.", "Убрать", "Отмена"))
        {
            return;
        }

        try
        {
            await _api.DeleteAsync(id);
            await Shell.Current.GoToAsync("..");
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}

[QueryProperty(nameof(PublicationId), "id")]
public partial class PublicationFormViewModel : ObservableObject
{
    private readonly ScienceApiService _api;
    private readonly ScienceFeed _feed;

    [ObservableProperty] private string publicationId = "";
    [ObservableProperty] private string title = "";
    [ObservableProperty] private string authorsText = "";
    [ObservableProperty] private string yearText = "";
    [ObservableProperty] private string journal = "";
    [ObservableProperty] private string city = "";
    [ObservableProperty] private string publisher = "";
    [ObservableProperty] private string volume = "";
    [ObservableProperty] private string issue = "";
    [ObservableProperty] private string pagesFrom = "";
    [ObservableProperty] private string pagesTo = "";
    [ObservableProperty] private string pageCountText = "";
    [ObservableProperty] private string doi = "";
    [ObservableProperty] private string edn = "";
    [ObservableProperty] private string language = "ru";
    [ObservableProperty] private string abstractText = "";
    [ObservableProperty] private string keywords = "";
    [ObservableProperty] private string url = "";
    [ObservableProperty] private bool confirmPossible;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private ScienceType? selectedType;
    [ObservableProperty] private string heading = "Новая публикация";

    public ObservableCollection<ScienceType> Types { get; } = [];

    public PublicationFormViewModel(ScienceApiService api, ScienceFeed feed)
    {
        _api = api;
        _feed = feed;
    }

    [RelayCommand]
    private async Task AppearingAsync()
    {
        if (Types.Count == 0)
        {
            try
            {
                foreach (var type in await _api.TypesAsync() ?? [])
                {
                    Types.Add(type);
                }
            }
            catch (ApiException)
            {
                foreach (var type in PublicationListViewModel.FallbackTypes())
                {
                    Types.Add(type);
                }
            }

            SelectedType = Types.FirstOrDefault();
        }

        if (!Guid.TryParse(PublicationId, out var id))
        {
            Heading = "Новая публикация";
            return;
        }

        Heading = "Правка публикации";
        var snapshot = await _feed.DetailsAsync(id);
        var details = snapshot.Value;
        if (details is null)
        {
            ErrorMessage = snapshot.Notice ?? "Публикация не найдена.";
            return;
        }

        Title = details.Title;
        AuthorsText = string.Join(Environment.NewLine, details.Authors.OrderBy(author => author.AuthorOrder).Select(author => author.FullName));
        YearText = details.Year?.ToString(CultureInfo.CurrentCulture) ?? "";
        Journal = details.Journal ?? "";
        City = details.City ?? "";
        Publisher = details.Publisher ?? "";
        Volume = details.Volume ?? "";
        Issue = details.Issue ?? "";
        PagesFrom = details.PagesFrom ?? "";
        PagesTo = details.PagesTo ?? "";
        PageCountText = details.PageCount?.ToString(CultureInfo.CurrentCulture) ?? "";
        Doi = details.Doi ?? "";
        Edn = details.Edn ?? "";
        Language = details.Language ?? "ru";
        AbstractText = details.Abstract ?? "";
        Keywords = details.Keywords ?? "";
        Url = details.Url ?? "";
        SelectedType = Types.FirstOrDefault(type => type.Code == details.TypeCode) ?? SelectedType;
        if (!details.CanEdit)
        {
            ErrorMessage = "Эту общую запись может править только единственный владелец или администратор.";
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            ErrorMessage = "Укажите название.";
            return;
        }

        if (SelectedType is null || string.IsNullOrWhiteSpace(SelectedType.Code))
        {
            ErrorMessage = "Выберите вид публикации.";
            return;
        }

        int? year = null;
        if (!string.IsNullOrWhiteSpace(YearText))
        {
            if (!int.TryParse(YearText.Trim(), out var parsedYear))
            {
                ErrorMessage = "Год должен быть числом.";
                return;
            }

            year = parsedYear;
        }

        int? pageCount = null;
        if (!string.IsNullOrWhiteSpace(PageCountText))
        {
            if (!int.TryParse(PageCountText.Trim(), out var parsedPages) || parsedPages < 0)
            {
                ErrorMessage = "Число страниц должно быть неотрицательным.";
                return;
            }

            pageCount = parsedPages;
        }

        var authors = AuthorsText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select((name, index) => new ScienceAuthorInput { FullName = name, AuthorOrder = index + 1 })
            .ToList();
        var body = new ScienceWrite
        {
            Title = Title.Trim(),
            PublicationType = SelectedType.Code,
            Year = year,
            Journal = Blank(Journal),
            City = Blank(City),
            Publisher = Blank(Publisher),
            Volume = Blank(Volume),
            Issue = Blank(Issue),
            PagesFrom = Blank(PagesFrom),
            PagesTo = Blank(PagesTo),
            PageCount = pageCount,
            Doi = Blank(Doi),
            Edn = Blank(Edn),
            Language = Blank(Language),
            Abstract = Blank(AbstractText),
            Keywords = Blank(Keywords),
            Url = Blank(Url),
            Authors = authors,
            ConfirmPossibleDuplicate = ConfirmPossible
        };

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            ScienceWorkDetails? saved;
            if (Guid.TryParse(PublicationId, out var id))
            {
                saved = await _api.UpdateAsync(id, body);
            }
            else
            {
                saved = await _api.CreateAsync(body);
            }

            if (saved is null)
            {
                ErrorMessage = "Сервер не вернул карточку.";
                return;
            }

            await Shell.Current.GoToAsync("..");
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public partial class ScienceStatisticsViewModel : ObservableObject
{
    private readonly ScienceFeed _feed;

    [ObservableProperty] private string summary = "";
    [ObservableProperty] private string? notice;
    [ObservableProperty] private bool isBusy;

    public ObservableCollection<ChartLine> Years { get; } = [];
    public ObservableCollection<ChartLine> Types { get; } = [];
    public ObservableCollection<string> Trends { get; } = [];
    public ObservableCollection<string> HirschTrend { get; } = [];

    public ScienceStatisticsViewModel(ScienceFeed feed) => _feed = feed;

    [RelayCommand]
    private async Task AppearingAsync()
    {
        try
        {
            IsBusy = true;
            var snapshot = await _feed.SummaryAsync();
            Notice = snapshot.Notice;
            var statistics = snapshot.Value;
            if (statistics is null)
            {
                Summary = snapshot.Notice ?? "Нет данных.";
                return;
            }

            var citations = statistics.CitationSum is int sum ? sum.ToString(CultureInfo.CurrentCulture) : "нет известных значений";
            Summary = string.Join("\n",
            [
                "Всего: " + statistics.TotalPublications,
                "За текущий год: " + statistics.CurrentYearPublications,
                ScienceHomeViewModel.HirschLine(statistics.Hirsch),
                statistics.OfficialHirsch?.HIndex is int official ? "Официальный индекс Хирша: " + official : "Официальный индекс Хирша не введён",
                "Цитирования (" + (statistics.CitationSourceLabel ?? "источник") + "): " + citations,
                "С DOI: " + statistics.WithDoi + ", с EDN: " + statistics.WithEdn,
                "Статьи: " + statistics.ArticleCount + ", монографии: " + statistics.MonographCount + ", учебники: " + statistics.TextbookCount,
                "Пособия: " + statistics.StudyGuideCount + ", конференции: " + statistics.ConferenceCount,
                "Авторы: " + statistics.DistinctAuthorCount + ", соавторы: " + statistics.CoauthorCount,
                statistics.CoauthorDefinition,
                statistics.Hirsch?.Message ?? ""
            ]);
            Fill(Years, statistics.Years.Select(point => (point.Year.ToString(CultureInfo.CurrentCulture), point.Count)));
            Fill(Types, statistics.Types.Select(point => (string.IsNullOrWhiteSpace(point.Name) ? point.Code : point.Name, point.Count)));
            Trends.Clear();
            foreach (var point in statistics.CitationTrend)
            {
                var value = point.Value is int known ? known.ToString(CultureInfo.CurrentCulture) : "неизвестно";
                Trends.Add($"{point.Year}: {value} (известных публикаций: {point.KnownCount})");
            }

            HirschTrend.Clear();
            foreach (var point in statistics.HirschTrend)
            {
                var value = point.Value is int known ? known.ToString(CultureInfo.CurrentCulture) : "неизвестно";
                HirschTrend.Add($"{point.Year}: h = {value}");
            }
        }
        catch (Exception ex)
        {
            Notice = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static void Fill(ObservableCollection<ChartLine> target, IEnumerable<(string Label, int Count)> points)
    {
        var list = points.ToList();
        target.Clear();
        var max = Math.Max(1, list.Count == 0 ? 1 : list.Max(point => point.Count));
        foreach (var point in list)
        {
            target.Add(new ChartLine
            {
                Label = point.Label,
                ValueText = point.Count.ToString(CultureInfo.CurrentCulture),
                Width = 24 + 200d * point.Count / max
            });
        }
    }
}

public partial class ScienceReportViewModel : ObservableObject
{
    private readonly ScienceApiService _api;

    [ObservableProperty] private string format = "DOCX";
    [ObservableProperty] private string kind = "Нумерованный список";
    [ObservableProperty] private bool annual;
    [ObservableProperty] private string yearFrom = "";
    [ObservableProperty] private string yearTo = "";
    [ObservableProperty] private string teacherName = "";
    [ObservableProperty] private string department = "";
    [ObservableProperty] private string university = "";
    [ObservableProperty] private string? status;
    [ObservableProperty] private bool isBusy;

    public IReadOnlyList<string> Formats { get; } = ["DOCX", "XLSX", "PDF"];
    public IReadOnlyList<string> Kinds { get; } = ["Нумерованный список", "Таблица"];

    public ScienceReportViewModel(ScienceApiService api) => _api = api;

    [RelayCommand]
    private async Task BuildAsync()
    {
        if (!TryYear(YearFrom, out var from) || !TryYear(YearTo, out var to))
        {
            Status = "Год должен быть числом или остаться пустым.";
            return;
        }

        var extension = Format.ToLowerInvariant();
        var path = Annual
            ? "api/reports/annual"
            : extension switch
            {
                "xlsx" => "api/reports/bibliography/xlsx",
                "pdf" => "api/reports/bibliography/pdf",
                _ => "api/reports/bibliography/docx"
            };
        if (Annual && extension is not ("docx" or "xlsx" or "pdf"))
        {
            extension = "docx";
        }

        var request = new ScienceReportRequest
        {
            Kind = Kind.StartsWith("Таб", StringComparison.Ordinal) ? "Table" : "List",
            YearFrom = from,
            YearTo = to,
            Sort = "year",
            CitationSource = "eLibrary",
            TeacherName = Blank(TeacherName),
            Department = Blank(Department),
            UniversityName = Blank(University),
            Format = extension
        };

        try
        {
            IsBusy = true;
            Status = null;
            var bytes = await _api.ReportAsync(path, request);
            var name = (Annual ? "godovoy-otchet" : "nauchnye-trudy") + "." + extension;
            var file = Path.Combine(FileSystem.CacheDirectory, name);
            await File.WriteAllBytesAsync(file, bytes);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = Annual ? "Годовой научный отчёт" : "Список научных трудов",
                File = new ShareFile(file)
            });
            Status = "Файл подготовлен: " + name;
        }
        catch (ApiException ex)
        {
            Status = ex.Message;
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static bool TryYear(string text, out int? year)
    {
        year = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!int.TryParse(text.Trim(), out var parsed))
        {
            return false;
        }

        year = parsed;
        return true;
    }

    private static string? Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public partial class ScienceImportViewModel : ObservableObject
{
    private readonly ScienceApiService _api;
    private readonly AuthSession _session;

    [ObservableProperty] private string? status;
    [ObservableProperty] private bool isBusy;

    public ObservableCollection<ScienceImportResult> History { get; } = [];

    public ScienceImportViewModel(ScienceApiService api, AuthSession session)
    {
        _api = api;
        _session = session;
    }

    [RelayCommand]
    private async Task AppearingAsync() => await ReloadAsync();

    [RelayCommand]
    private async Task PickAsync()
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Готовый JSON импорта публикаций",
            FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.WinUI, [".json"] },
                { DevicePlatform.Android, ["application/json"] }
            })
        });
        if (file is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            Status = null;
            await using var stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream);
            var text = await reader.ReadToEndAsync();
            var node = JsonNode.Parse(text) as JsonObject ?? throw new JsonException("Ожидается JSON-объект пакета.");
            if (!string.IsNullOrWhiteSpace(_session.UserId))
            {
                node["teacherId"] = _session.UserId;
            }

            var result = await _api.ImportAsync(node);
            Status = result is null
                ? "Сервер не вернул итог импорта."
                : "Импорт завершён. Внешние сайты не вызывались. " + result.Summary;
            await ReloadAsync();
        }
        catch (ApiException ex)
        {
            Status = ex.Message;
        }
        catch (JsonException)
        {
            Status = "Файл не является JSON-пакетом публикаций.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadAsync()
    {
        try
        {
            var history = await _api.ImportHistoryAsync() ?? [];
            History.Clear();
            foreach (var item in history)
            {
                History.Add(item);
            }
        }
        catch (ApiException ex)
        {
            if (Status is null)
            {
                Status = ex.Message;
            }
        }
    }
}

public partial class ScienceDuplicatesViewModel : ObservableObject
{
    private readonly ScienceApiService _api;

    [ObservableProperty] private string? status;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool showEmpty;

    public ObservableCollection<ScienceDuplicate> Items { get; } = [];

    public ScienceDuplicatesViewModel(ScienceApiService api) => _api = api;

    [RelayCommand]
    private async Task AppearingAsync() => await LoadAsync();

    [RelayCommand]
    private Task LinkAsync(Guid id) => ResolveAsync(id, "link");

    [RelayCommand]
    private Task DismissAsync(Guid id) => ResolveAsync(id, "dismiss");

    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var items = await _api.DuplicatesAsync() ?? [];
            Items.Clear();
            foreach (var item in items)
            {
                Items.Add(item);
            }

            ShowEmpty = Items.Count == 0;
        }
        catch (ApiException ex)
        {
            Status = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResolveAsync(Guid id, string action)
    {
        try
        {
            await _api.ResolveAsync(id, action);
            Status = action == "link" ? "Запись связана с личным списком." : "Пара отклонена.";
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            Status = ex.Message;
        }
    }
}
