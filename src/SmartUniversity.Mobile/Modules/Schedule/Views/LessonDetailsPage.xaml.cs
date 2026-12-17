using SmartUniversity.Mobile.Modules.Schedule.ViewModels;

namespace SmartUniversity.Mobile.Modules.Schedule.Views;

[QueryProperty(nameof(LessonIdText), "id")]
public partial class LessonDetailsPage : ContentPage
{
    private readonly LessonDetailsViewModel _viewModel;

    public LessonDetailsPage()
    {
        InitializeComponent();
        _viewModel = SchedulePages.Resolve<LessonDetailsViewModel>();
        BindingContext = _viewModel;
    }

    public string LessonIdText
    {
        set => _viewModel.LessonIdText = Uri.UnescapeDataString(value);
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
