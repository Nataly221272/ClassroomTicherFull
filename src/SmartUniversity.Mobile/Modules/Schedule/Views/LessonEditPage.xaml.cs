using SmartUniversity.Mobile.Modules.Schedule.ViewModels;

namespace SmartUniversity.Mobile.Modules.Schedule.Views;

[QueryProperty(nameof(LessonIdText), "id")]
public partial class LessonEditPage : ContentPage
{
    private readonly LessonFormViewModel _viewModel;

    public LessonEditPage()
    {
        InitializeComponent();
        _viewModel = SchedulePages.Resolve<LessonFormViewModel>();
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
