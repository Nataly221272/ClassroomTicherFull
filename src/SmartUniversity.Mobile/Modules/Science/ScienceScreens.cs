using Microsoft.Maui.Controls.Shapes;
using SmartUniversity.Mobile.Modules.Science.Models;
using SmartUniversity.Mobile.Modules.Science.ViewModels;
using static SmartUniversity.Mobile.Modules.Science.ScienceLayout;
using static SmartUniversity.Mobile.Modules.Science.ScienceUi;

namespace SmartUniversity.Mobile.Modules.Science;

public sealed class ScienceTabPage : ContentPage
{
    private readonly ScienceHomeViewModel _viewModel = SciencePages.Resolve<ScienceHomeViewModel>();

    public ScienceTabPage()
    {
        Title = "Наука";
        BindingContext = _viewModel;
        Content = new ScrollView
        {
            Content = Column(
                Title("Научная деятельность"),
                BindLabel(nameof(ScienceHomeViewModel.Notice), "Subtitle"),
                Busy(),
                Card(BindLabel(nameof(ScienceHomeViewModel.TotalText)), BindLabel(nameof(ScienceHomeViewModel.YearText)), BindLabel(nameof(ScienceHomeViewModel.HirschText)), BindLabel(nameof(ScienceHomeViewModel.UpdatedText))),
                CommandButton("Список публикаций", nameof(ScienceHomeViewModel.OpenListCommand)),
                CommandButton("Добавить публикацию", nameof(ScienceHomeViewModel.OpenCreateCommand)),
                CommandButton("Статистика", nameof(ScienceHomeViewModel.OpenStatisticsCommand)),
                CommandButton("Отчёт", nameof(ScienceHomeViewModel.OpenReportCommand)),
                CommandButton("Импорт JSON", nameof(ScienceHomeViewModel.OpenImportsCommand)),
                CommandButton("Возможные дубли", nameof(ScienceHomeViewModel.OpenDuplicatesCommand)))
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }
}

public sealed class PublicationListPage : ContentPage
{
    private readonly PublicationListViewModel _viewModel = SciencePages.Resolve<PublicationListViewModel>();

    public PublicationListPage()
    {
        Title = "Публикации";
        BindingContext = _viewModel;
        var list = new CollectionView { SelectionMode = SelectionMode.Single };
        list.SetBinding(ItemsView.ItemsSourceProperty, nameof(PublicationListViewModel.Items));
        list.ItemTemplate = new DataTemplate(() =>
        {
            var title = new Label { FontAttributes = FontAttributes.Bold };
            title.SetBinding(Label.TextProperty, nameof(ScienceWork.Title));
            var authors = new Label();
            authors.SetBinding(Label.TextProperty, nameof(ScienceWork.Authors));
            var meta = new Label();
            meta.SetBinding(Label.TextProperty, nameof(ScienceWork.Meta));
            return new Border
            {
                Padding = 12,
                Margin = new Thickness(0, 0, 0, 8),
                StrokeThickness = 0,
                BackgroundColor = CardColor(),
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new VerticalStackLayout { Spacing = 4, Children = { title, authors, meta } }
            };
        });
        list.SelectionChanged += async (_, args) =>
        {
            if (args.CurrentSelection.FirstOrDefault() is ScienceWork work)
            {
                list.SelectedItem = null;
                await _viewModel.OpenCommand.ExecuteAsync(work);
            }
        };

        var search = new Entry { Placeholder = "Название, автор, DOI или EDN" };
        search.SetBinding(Entry.TextProperty, nameof(PublicationListViewModel.SearchText));
        var year = new Entry { Placeholder = "Год", Keyboard = Keyboard.Numeric };
        year.SetBinding(Entry.TextProperty, nameof(PublicationListViewModel.YearText));
        var type = new Picker { Title = "Вид" };
        type.ItemDisplayBinding = new Binding(nameof(ScienceType.Name));
        type.SetBinding(Picker.ItemsSourceProperty, nameof(PublicationListViewModel.Types));
        type.SetBinding(Picker.SelectedItemProperty, nameof(PublicationListViewModel.SelectedType));
        var empty = new Label { Text = "Публикаций не найдено", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        empty.SetBinding(VisualElement.IsVisibleProperty, nameof(PublicationListViewModel.ShowEmpty));

        Content = new Grid
        {
            Padding = 16,
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
            RowSpacing = 8,
            Children =
            {
                Column(search, year, type, CommandButton("Найти", nameof(PublicationListViewModel.LoadCommand)), BindLabel(nameof(PublicationListViewModel.Notice), "Subtitle"), BindLabel(nameof(PublicationListViewModel.ErrorMessage), "ErrorLabel"), Busy()).Row(0),
                new Grid { Children = { list, empty } }.Row(1)
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }
}

public sealed class PublicationDetailsPage : ContentPage
{
    private readonly PublicationDetailsViewModel _viewModel = SciencePages.Resolve<PublicationDetailsViewModel>();

    public PublicationDetailsPage()
    {
        Title = "Публикация";
        BindingContext = _viewModel;
        var edit = CommandButton("Править", nameof(PublicationDetailsViewModel.EditCommand));
        edit.SetBinding(VisualElement.IsVisibleProperty, nameof(PublicationDetailsViewModel.CanEdit));
        var favorite = new Button();
        favorite.SetBinding(Button.TextProperty, nameof(PublicationDetailsViewModel.FavoriteText));
        favorite.SetBinding(Button.CommandProperty, nameof(PublicationDetailsViewModel.FavoriteCommand));
        Content = new ScrollView
        {
            Content = Column(
                BindLabel(nameof(PublicationDetailsViewModel.Title), "PageTitle"),
                BindLabel(nameof(PublicationDetailsViewModel.Notice), "Subtitle"),
                BindLabel(nameof(PublicationDetailsViewModel.ErrorMessage), "ErrorLabel"),
                Busy(),
                Card(BindLabel(nameof(PublicationDetailsViewModel.Bibliography))),
                BindLabel(nameof(PublicationDetailsViewModel.Facts)),
                BindLabel(nameof(PublicationDetailsViewModel.Authors)),
                edit,
                favorite,
                CommandButton("Убрать из списка", nameof(PublicationDetailsViewModel.RemoveCommand)))
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }
}

public sealed class PublicationFormPage : ContentPage
{
    private readonly PublicationFormViewModel _viewModel = SciencePages.Resolve<PublicationFormViewModel>();

    public PublicationFormPage()
    {
        Title = "Публикация";
        BindingContext = _viewModel;
        var type = new Picker { Title = "Вид публикации" };
        type.ItemDisplayBinding = new Binding(nameof(ScienceType.Name));
        type.SetBinding(Picker.ItemsSourceProperty, nameof(PublicationFormViewModel.Types));
        type.SetBinding(Picker.SelectedItemProperty, nameof(PublicationFormViewModel.SelectedType));
        var confirm = new Switch();
        confirm.SetBinding(Switch.IsToggledProperty, nameof(PublicationFormViewModel.ConfirmPossible));
        Content = new ScrollView
        {
            Content = Column(
                BindLabel(nameof(PublicationFormViewModel.Heading), "PageTitle"),
                BindLabel(nameof(PublicationFormViewModel.ErrorMessage), "ErrorLabel"),
                Busy(),
                type,
                TextField("Название", nameof(PublicationFormViewModel.Title)),
                TextArea("Авторы, каждый с новой строки", nameof(PublicationFormViewModel.AuthorsText)),
                TextField("Год", nameof(PublicationFormViewModel.YearText), Keyboard.Numeric),
                TextField("Журнал или сборник", nameof(PublicationFormViewModel.Journal)),
                TextField("Город", nameof(PublicationFormViewModel.City)),
                TextField("Издательство", nameof(PublicationFormViewModel.Publisher)),
                TextField("Том", nameof(PublicationFormViewModel.Volume)),
                TextField("Номер", nameof(PublicationFormViewModel.Issue)),
                TextField("Страница с", nameof(PublicationFormViewModel.PagesFrom)),
                TextField("Страница по", nameof(PublicationFormViewModel.PagesTo)),
                TextField("Всего страниц", nameof(PublicationFormViewModel.PageCountText), Keyboard.Numeric),
                TextField("DOI", nameof(PublicationFormViewModel.Doi)),
                TextField("EDN", nameof(PublicationFormViewModel.Edn)),
                TextField("Язык", nameof(PublicationFormViewModel.Language)),
                TextArea("Аннотация", nameof(PublicationFormViewModel.AbstractText)),
                TextField("Ключевые слова", nameof(PublicationFormViewModel.Keywords)),
                TextField("Ссылка http или https", nameof(PublicationFormViewModel.Url)),
                new HorizontalStackLayout
                {
                    Spacing = 8,
                    Children = { confirm, new Label { Text = "Сохранить, даже если название похоже на уже имеющееся", VerticalOptions = LayoutOptions.Center } }
                },
                CommandButton("Сохранить", nameof(PublicationFormViewModel.SaveCommand)))
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }
}

public sealed class StatisticsPage : ContentPage
{
    private readonly ScienceStatisticsViewModel _viewModel = SciencePages.Resolve<ScienceStatisticsViewModel>();

    public StatisticsPage()
    {
        Title = "Статистика";
        BindingContext = _viewModel;
        Content = new ScrollView
        {
            Content = Column(
                Title("Статистика"),
                BindLabel(nameof(ScienceStatisticsViewModel.Notice), "Subtitle"),
                Busy(),
                BindLabel(nameof(ScienceStatisticsViewModel.Summary)),
                Title("По годам"),
                Bars(nameof(ScienceStatisticsViewModel.Years)),
                Title("По видам"),
                Bars(nameof(ScienceStatisticsViewModel.Types)),
                Title("Цитирования по годам"),
                Lines(nameof(ScienceStatisticsViewModel.Trends)),
                Title("Индекс Хирша по годам"),
                Lines(nameof(ScienceStatisticsViewModel.HirschTrend)))
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }
}

public sealed class ReportPage : ContentPage
{
    private readonly ScienceReportViewModel _viewModel = SciencePages.Resolve<ScienceReportViewModel>();

    public ReportPage()
    {
        Title = "Отчёт";
        BindingContext = _viewModel;
        Content = new ScrollView
        {
            Content = Column(
                Title("Отчёт"),
                new Label { Text = "Файл формируется на сервере и открывается через системный обмен. Адрес сервера здесь не указывается." },
                PickerOf(nameof(ScienceReportViewModel.Formats), nameof(ScienceReportViewModel.Format), "Формат"),
                PickerOf(nameof(ScienceReportViewModel.Kinds), nameof(ScienceReportViewModel.Kind), "Вид списка"),
                Toggle("Годовой отчёт", nameof(ScienceReportViewModel.Annual)),
                TextField("Год с", nameof(ScienceReportViewModel.YearFrom), Keyboard.Numeric),
                TextField("Год по", nameof(ScienceReportViewModel.YearTo), Keyboard.Numeric),
                TextField("Преподаватель", nameof(ScienceReportViewModel.TeacherName)),
                TextField("Кафедра", nameof(ScienceReportViewModel.Department)),
                TextField("Университет", nameof(ScienceReportViewModel.University)),
                CommandButton("Сформировать", nameof(ScienceReportViewModel.BuildCommand)),
                Busy(),
                BindLabel(nameof(ScienceReportViewModel.Status), "Subtitle"))
        };
    }
}

public sealed class ImportHistoryPage : ContentPage
{
    private readonly ScienceImportViewModel _viewModel = SciencePages.Resolve<ScienceImportViewModel>();

    public ImportHistoryPage()
    {
        Title = "Импорт";
        BindingContext = _viewModel;
        var list = new CollectionView();
        list.SetBinding(ItemsView.ItemsSourceProperty, nameof(ScienceImportViewModel.History));
        list.ItemTemplate = new DataTemplate(() =>
        {
            var label = new Label();
            label.SetBinding(Label.TextProperty, nameof(ScienceImportResult.Summary));
            return new Border
            {
                Padding = 12,
                Margin = new Thickness(0, 0, 0, 8),
                StrokeThickness = 0,
                BackgroundColor = CardColor(),
                Content = label
            };
        });
        Content = new Grid
        {
            Padding = 16,
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
            Children =
            {
                Column(
                    Title("Импорт JSON"),
                    new Label { Text = "Берётся готовый файл. eLIBRARY, ORCID, Crossref и OpenAlex из приложения не вызываются." },
                    CommandButton("Выбрать JSON", nameof(ScienceImportViewModel.PickCommand)),
                    Busy(),
                    BindLabel(nameof(ScienceImportViewModel.Status), "Subtitle")).Row(0),
                list.Row(1)
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }
}

public sealed class DuplicatesPage : ContentPage
{
    private readonly ScienceDuplicatesViewModel _viewModel = SciencePages.Resolve<ScienceDuplicatesViewModel>();

    public DuplicatesPage()
    {
        Title = "Дубли";
        BindingContext = _viewModel;
        var list = new CollectionView();
        list.SetBinding(ItemsView.ItemsSourceProperty, nameof(ScienceDuplicatesViewModel.Items));
        list.ItemTemplate = new DataTemplate(() =>
        {
            var title = new Label { FontAttributes = FontAttributes.Bold };
            title.SetBinding(Label.TextProperty, nameof(ScienceDuplicate.TitleText));
            var kind = new Label();
            kind.SetBinding(Label.TextProperty, nameof(ScienceDuplicate.KindText));
            var reason = new Label();
            reason.SetBinding(Label.TextProperty, nameof(ScienceDuplicate.Reason));
            var link = new Button { Text = "Связать со списком" };
            link.SetBinding(Button.CommandProperty, new Binding(nameof(ScienceDuplicatesViewModel.LinkCommand), source: _viewModel));
            link.SetBinding(Button.CommandParameterProperty, nameof(ScienceDuplicate.Id));
            var dismiss = new Button { Text = "Отклонить" };
            dismiss.SetBinding(Button.CommandProperty, new Binding(nameof(ScienceDuplicatesViewModel.DismissCommand), source: _viewModel));
            dismiss.SetBinding(Button.CommandParameterProperty, nameof(ScienceDuplicate.Id));
            return new Border
            {
                Padding = 12,
                Margin = new Thickness(0, 0, 0, 8),
                StrokeThickness = 0,
                BackgroundColor = CardColor(),
                Content = new VerticalStackLayout { Spacing = 6, Children = { title, kind, reason, link, dismiss } }
            };
        });
        var empty = new Label { Text = "Нет пар, ожидающих проверки", HorizontalOptions = LayoutOptions.Center };
        empty.SetBinding(VisualElement.IsVisibleProperty, nameof(ScienceDuplicatesViewModel.ShowEmpty));
        Content = new Grid
        {
            Padding = 16,
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
            Children =
            {
                Column(Title("Возможные дубли"), new Label { Text = "Точные DOI и EDN не объединяются автоматически. Объединение двух записей доступно только администратору." }, Busy(), BindLabel(nameof(ScienceDuplicatesViewModel.Status), "Subtitle")).Row(0),
                new Grid { Children = { list, empty } }.Row(1)
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }
}

internal static class ScienceUi
{
    public static Label Title(string text) => new() { Text = text, Style = Style("PageTitle") };

    public static Label BindLabel(string path, string? style = null)
    {
        var label = new Label();
        if (style is not null)
        {
            label.Style = Style(style);
        }

        label.SetBinding(Label.TextProperty, path);
        return label;
    }

    public static Button CommandButton(string text, string command)
    {
        var button = new Button { Text = text, Style = Style("PrimaryButton") };
        button.SetBinding(Button.CommandProperty, command);
        return button;
    }

    public static Entry TextField(string placeholder, string path, Keyboard? keyboard = null)
    {
        var entry = new Entry { Placeholder = placeholder, Keyboard = keyboard ?? Keyboard.Default };
        entry.SetBinding(Entry.TextProperty, path);
        return entry;
    }

    public static Editor TextArea(string placeholder, string path)
    {
        var editor = new Editor { Placeholder = placeholder, AutoSize = EditorAutoSizeOption.TextChanges, MinimumHeightRequest = 80 };
        editor.SetBinding(Editor.TextProperty, path);
        return editor;
    }

    public static ActivityIndicator Busy()
    {
        var indicator = new ActivityIndicator();
        indicator.SetBinding(ActivityIndicator.IsRunningProperty, "IsBusy");
        indicator.SetBinding(VisualElement.IsVisibleProperty, "IsBusy");
        return indicator;
    }

    public static VerticalStackLayout Column(params IView[] views)
    {
        var layout = new VerticalStackLayout { Padding = 16, Spacing = 10 };
        foreach (var view in views)
        {
            layout.Children.Add(view);
        }

        return layout;
    }

    public static Border Card(params IView[] views)
    {
        var layout = new VerticalStackLayout { Spacing = 4 };
        foreach (var view in views)
        {
            layout.Children.Add(view);
        }

        return new Border
        {
            Padding = 12,
            StrokeThickness = 0,
            BackgroundColor = CardColor(),
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = layout
        };
    }

    public static CollectionView Bars(string path)
    {
        var list = new CollectionView { SelectionMode = SelectionMode.None, HeightRequest = 220 };
        list.SetBinding(ItemsView.ItemsSourceProperty, path);
        list.ItemTemplate = new DataTemplate(() =>
        {
            var label = new Label { WidthRequest = 110 };
            label.SetBinding(Label.TextProperty, nameof(ChartLine.Label));
            var bar = new BoxView { HeightRequest = 14, Color = BarColor(), HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Center };
            bar.SetBinding(VisualElement.WidthRequestProperty, nameof(ChartLine.Width));
            var value = new Label();
            value.SetBinding(Label.TextProperty, nameof(ChartLine.ValueText));
            return new Grid
            {
                ColumnDefinitions = [new ColumnDefinition(110), new ColumnDefinition(GridLength.Star), new ColumnDefinition(40)],
                Padding = new Thickness(0, 4),
                Children = { label, bar.Column(1), value.Column(2) }
            };
        });
        return list;
    }

    public static CollectionView Lines(string path)
    {
        var list = new CollectionView { SelectionMode = SelectionMode.None, HeightRequest = 160 };
        list.SetBinding(ItemsView.ItemsSourceProperty, path);
        list.ItemTemplate = new DataTemplate(() =>
        {
            var label = new Label();
            label.SetBinding(Label.TextProperty, new Binding("."));
            return label;
        });
        return list;
    }

    public static Picker PickerOf(string items, string selected, string title)
    {
        var picker = new Picker { Title = title };
        picker.SetBinding(Picker.ItemsSourceProperty, items);
        picker.SetBinding(Picker.SelectedItemProperty, selected);
        return picker;
    }

    public static HorizontalStackLayout Toggle(string text, string path)
    {
        var toggle = new Switch();
        toggle.SetBinding(Switch.IsToggledProperty, path);
        return new HorizontalStackLayout
        {
            Spacing = 8,
            Children = { toggle, new Label { Text = text, VerticalOptions = LayoutOptions.Center } }
        };
    }

    public static Color CardColor()
        => Application.Current?.Resources.TryGetValue("BrandPrimarySoft", out var value) == true && value is Color color
            ? color
            : Colors.WhiteSmoke;

    public static Color BarColor()
        => Application.Current?.Resources.TryGetValue("BrandPrimary", out var value) == true && value is Color color
            ? color
            : Colors.SteelBlue;

    private static Style? Style(string key)
        => Application.Current?.Resources.TryGetValue(key, out var value) == true ? value as Style : null;
}

internal static class ScienceLayout
{
    public static T Row<T>(this T view, int row) where T : BindableObject
    {
        Grid.SetRow(view, row);
        return view;
    }

    public static T Column<T>(this T view, int column) where T : BindableObject
    {
        Grid.SetColumn(view, column);
        return view;
    }
}
